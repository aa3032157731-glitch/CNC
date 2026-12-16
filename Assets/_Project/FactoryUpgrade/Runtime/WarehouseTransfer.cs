using System;
using System.Collections.Generic;
using CNC.DigitalTwin;
using CNC.TrainAR;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>
    /// ST09 全程只有一条实物流。筒纱在皮带、夹头、托盘之间换父节点，货叉运送整盘。
    /// 运动坐标均为工位局部米。各机构只消费本工位的仿真时间，暂停或拆解时原地等待。
    /// </summary>
    public partial class ST09_VisionWarehouseAnimator
    {
        public const float DockZ = 2.82f, DockY = .532f, StageZ = .94f;
        public const float DeckTop = .127f, ForkSeat = .075f;
        const float BeltY = .717f, InfeedZ = -9.25f, Pitch = .56f;
        const float Lift = .56f, ToolLength = .59f, Clearance = .063f;
        const float ForkClear = -.039f;
        static readonly Vector3 Pick = new Vector3(0, BeltY, -.51f);
        static readonly Vector3 Loading = new Vector3(0, DockY, StageZ);
        static readonly Vector3 Dispatch = new Vector3(2.2f, 1.13f, 7.2f);
        readonly List<Transform> _belt = new List<Transform>(18);
        readonly Queue<int> _stock = new Queue<int>(16);
        IEnumerator<int> _robot, _crane;
        Transform _held, _platform;
        int _placed, _nextSlot;
        float _dt, _clock;
        bool _rush, _initialized, _lifting;

        public bool CanFeedConveyor => _initialized && CanMove &&
            (_belt.Count == 0 || _belt[_belt.Count-1].localPosition.z >= InfeedZ + Pitch);
        public bool TransferEnabled => _initialized && CanMove;
        bool CanMove => isRunning && !_faultRobotJamActive && !_faultCraneActive &&
            viewMode != TrainARViewMode.Exploded &&
            (SimulationState.Instance == null || SimulationState.Instance.isRunning) &&
            _infeed.localPosition.sqrMagnitude < .000001f &&
            craneMastTravelZ.parent.localPosition.sqrMagnitude < .000001f;

        public bool TryFeedCone(Transform item)
        {
            if (!item || !CanFeedConveyor || _belt.Contains(item)) return false;
            Vector3 entry = new Vector3(0, BeltY, InfeedZ);
            if ((transform.InverseTransformPoint(item.position) - entry).sqrMagnitude > .0001f) return false;
            item.SetParent(_infeed, true);
            item.localPosition = entry;
            item.localRotation = Quaternion.identity;
            item.localScale = Vector3.one;
            _belt.Add(item);
            return true;
        }

        // 首件随后会离开原节点，因此皮带基准不能跟随首件。
        Transform _infeed, _rack, _dock;
        void Start()
        {
            _infeed = conveyorCones[0].parent;
            _rack = transform.Find("05_SmartRackMatrix");
            _dock = robotJ1Turret.parent;
            if (!stagingPallet || !emptyPalletSupply || !_infeed || !_rack)
            {
                Debug.LogError("ST09 缺少交接机构，请刷新仓储预制体。", this);
                enabled = false;
                return;
            }
            for (int i = 0; i < conveyorCones.Length; i++)
            {
                Transform item = conveyorCones[i];
                item.localPosition = InitialBeltPosition(i);
                _belt.Add(item);
            }
            for (int i = 0; i < warehouseSlotPallets.Length; i++)
                if (warehouseSlotPallets[i]) _stock.Enqueue(i);
            _nextSlot = _stock.Count % warehouseSlotPallets.Length;
            _robot = Sort().GetEnumerator();
            _crane = Store().GetEnumerator();
            _initialized = true;
            ApplyAllImmediate();
            PoseTool(Pick + Vector3.up * Lift, false);
            SetCrane(DockZ, DockY, 0f, -ForkSeat);
        }

        public static Vector3 InitialBeltPosition(int i) => Pick - Vector3.forward * (i * 1.37f);
        public static Vector3 OnPallet(int i) =>
            new Vector3((i & 1) == 0 ? -.242f : .242f, DeckTop, i < 2 ? .24f : -.24f);
        public static Vector3 SlotCenter(int i) =>
            new Vector3(i < 8 ? -2.2f : 2.2f, .37f + .76f * ((i % 8) / 2), 3.2f + 2f * (i % 2));

        public override void ApplyDistanceLod(int tier) => base.ApplyDistanceLod(Mathf.Min(1, tier));

        public override void TriggerDoffOrResetCycle()
        {
            // 只加快这一盘的实体循环，不能越过停机、缺料或满载条件。
            if (!_faultCraneActive && !_faultRobotJamActive) _rush = true;
        }

        protected override void TickKinematics(float dtScaled, bool fullDetail)
        {
            if (!_initialized || !CanMove || dtScaled <= 0) return;
            float remaining = dtScaled * (_rush ? 1.65f : 1f);
            while (remaining > .000001f)
            {
                _dt = Mathf.Min(remaining, 1f/60f);
                remaining -= _dt;
                _clock += _dt;
                // 夹头与被提筒纱完全离开辊面后才允许下一件进入取料位。
                float limit = _lifting ? Pick.z - Pitch : Pick.z;
                for (int i = 0; i < _belt.Count; i++)
                {
                    Vector3 pos = _belt[i].localPosition;
                    pos.z = Mathf.MoveTowards(pos.z, limit, 1.48f * _dt);
                    _belt[i].localPosition = pos;
                    limit = pos.z - Pitch;
                }
                _robot.MoveNext();
                _crane.MoveNext();
            }
            if (visionLaserCurtain)
                visionLaserCurtain.localScale = new Vector3(1, .91f + .09f * Mathf.Sin(_clock*14), 1);
        }

        // 一次运动的最后一帧严格落在目标点，然后才能换父节点。
        IEnumerable<int> Move(float seconds, Action<float> apply)
        {
            float t = 0;
            while (t < 1)
            {
                t = Mathf.Min(1, t + _dt / seconds);
                apply(t*t*(3f - 2f*t));
                yield return 0;
            }
        }

        // 在转台径向平面解肩、肘两个关节，腕轴反向补偿使筒纱始终竖直。
        void PoseTool(Vector3 bottom, bool closed)
        {
            Vector3 target = bottom + Vector3.up * ToolLength - robotJ1Turret.localPosition;
            float yaw = Mathf.Atan2(target.x, target.z);
            float r = new Vector2(target.x, target.z).magnitude - robotJ2Shoulder.localPosition.z;
            float y = target.y - robotJ2Shoulder.localPosition.y;
            float a = robotJ3Elbow.localPosition.y, b = robotJ5Wrist.localPosition.z;
            float bend = Mathf.Acos(Mathf.Clamp((r*r + y*y - a*a - b*b)/(2*a*b), -1, 1));
            float shoulder = Mathf.Atan2(r, y) - Mathf.Atan2(b*Mathf.Sin(bend), a + b*Mathf.Cos(bend));
            float elbow = bend - Mathf.PI * .5f;
            robotJ1Turret.localRotation = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0);
            robotJ2Shoulder.localRotation = Quaternion.Euler(shoulder * Mathf.Rad2Deg, 0, 0);
            robotJ3Elbow.localRotation = Quaternion.Euler(elbow * Mathf.Rad2Deg, 0, 0);
            robotJ5Wrist.localRotation = Quaternion.Euler(-(shoulder+elbow) * Mathf.Rad2Deg, 0, 0);
            Grip(closed ? 1 : 0);
        }

        void Grip(float closed)
        {
            float offset = Mathf.Lerp(.099f, .057f, closed);
            gripperLeft.localPosition = new Vector3(-offset, -.213f, 0);
            gripperRight.localPosition = new Vector3(offset, -.213f, 0);
        }

        IEnumerable<int> Sort()
        {
            Vector3 up = Vector3.up * Lift;
            while (true)
            {
                while (_placed == 4 || !stagingPallet || _belt.Count == 0 || _belt[0].localPosition.z < Pick.z) yield return 0;
                Vector3 drop = Loading + OnPallet(_placed);
                foreach (int f in Move(.37f, t=>PoseTool(Pick + up*(1-t), false))) yield return f;
                foreach (int f in Move(.12f, Grip)) yield return f;
                _lifting = true;
                _held = _belt[0];
                _belt.RemoveAt(0);
                _held.SetParent(robotJ5Wrist, true);
                foreach (int f in Move(.38f, t=>PoseTool(Pick + up*t, true))) yield return f;
                _lifting = false;
                foreach (int f in Move(.84f, t=>PoseTool(Vector3.Lerp(Pick,drop,t) + up, true))) yield return f;
                foreach (int f in Move(.36f, t=>PoseTool(drop + up*(1-t), true))) yield return f;
                _held.SetParent(stagingPallet, true);
                _held.localRotation = Quaternion.identity;
                _held = null;
                foreach (int f in Move(.12f, t=>Grip(1-t))) yield return f;
                foreach (int f in Move(.33f, t=>PoseTool(drop + up*t, false))) yield return f;
                _placed++;
                foreach (int f in Move(.53f, t=>PoseTool(Vector3.Lerp(drop,Pick,t) + up, false))) yield return f;
            }
        }

        void SetCrane(float z, float baseY, float x, float fork)
        {
            craneMastTravelZ.localPosition = new Vector3(0, 0, z);
            craneLiftCarriageY.localPosition = new Vector3(0, baseY - .07f, 0);
            craneShuttleForkX.localPosition = new Vector3(x, .07f + ForkSeat + fork, 0);
            forkSlideA.localPosition = new Vector3(x / 3, .07f + ForkSeat + fork, 0);
            forkSlideB.localPosition = new Vector3(2*x / 3, .07f + ForkSeat + fork, 0);
        }

        IEnumerable<int> Travel(float z, float y, float x, float height, float duration)
        {
            float fromZ = craneMastTravelZ.localPosition.z;
            float fromY = craneLiftCarriageY.localPosition.y + .07f;
            Vector3 start = craneShuttleForkX.localPosition;
            foreach (int f in Move(duration, t=>SetCrane(Mathf.Lerp(fromZ,z,t), Mathf.Lerp(fromY,y,t),
                Mathf.Lerp(start.x,x,t), Mathf.Lerp(start.y - .07f - ForkSeat,height,t)))) yield return f;
        }

        IEnumerable<int> Roll(Transform pal, Vector3 to, float duration)
        {
            Vector3 start = pal.localPosition;
            foreach (int f in Move(duration,t=>pal.localPosition = Vector3.Lerp(start,to,t))) yield return f;
        }

        IEnumerable<int> Store()
        {
            while (true)
            {
                while (_placed < 4) yield return 0;
                if (_stock.Count >= warehouseSlotPallets.Length)
                    foreach (int f in Retrieve()) yield return f;

                while (warehouseSlotPallets[_nextSlot]) _nextSlot = (_nextSlot+1) % warehouseSlotPallets.Length;
                int id = _nextSlot;
                Vector3 slot = SlotCenter(id);
                _platform = stagingPallet;
                stagingPallet = null;
                foreach (int f in Roll(_platform, new Vector3(0,DockY,DockZ), 1.28f)) yield return f;
                foreach (int f in Travel(DockZ,DockY,0,0,.18f)) yield return f;
                _platform.SetParent(craneShuttleForkX,true);
                foreach (int f in Travel(DockZ,DockY,0,Clearance,.16f)) yield return f;

                // 封闭供盘仓只补充空盘，放入的四件产品随原盘一起移动。
                Transform empty = emptyPalletSupply;
                Vector3 dispenser=empty.localPosition;
                foreach (int f in Roll(empty,Loading,1.05f)) yield return f;
                emptyPalletSupply = Instantiate(empty, _dock, false);
                emptyPalletSupply.localPosition = dispenser;
                stagingPallet = empty;
                _placed = 0;
                foreach (int f in Travel(slot.z,slot.y,0,Clearance,1.60f)) yield return f;
                foreach (int f in Travel(slot.z,slot.y,slot.x,Clearance,1.19f)) yield return f;
                foreach (int f in Travel(slot.z,slot.y,slot.x,0,.24f)) yield return f;
                _platform.SetParent(_rack,true);
                warehouseSlotPallets[id] = _platform.gameObject;
                _platform = null;
                _stock.Enqueue(id);
                _nextSlot = (id+1) % warehouseSlotPallets.Length;
                _rush = false;
                SyncWarehouseSlotsFromSim(true);
                foreach (int f in Travel(slot.z,slot.y,slot.x,ForkClear,.16f)) yield return f;
                foreach (int f in Travel(slot.z,slot.y,0,ForkClear,.91f)) yield return f;

                // 留一个周转位。满载后按先入先出取走最早的整盘，运至封闭发运口。
                if (_stock.Count == warehouseSlotPallets.Length)
                    foreach (int f in Retrieve()) yield return f;
                foreach (int f in Travel(DockZ,DockY,0,-ForkSeat,1.29f)) yield return f;
            }
        }

        IEnumerable<int> Retrieve()
        {
            int id = _stock.Peek();
            Vector3 origin = SlotCenter(id);
            foreach (int f in Travel(origin.z,origin.y,0,ForkClear,1.5f)) yield return f;
            foreach (int f in Travel(origin.z,origin.y,origin.x,ForkClear,.95f)) yield return f;
            foreach (int f in Travel(origin.z,origin.y,origin.x,0,.16f)) yield return f;
            _platform = warehouseSlotPallets[id].transform;
            _platform.SetParent(craneShuttleForkX,true);
            foreach (int f in Travel(origin.z,origin.y,origin.x,Clearance,.24f)) yield return f;
            foreach (int f in Travel(origin.z,origin.y,0,Clearance,1.05f)) yield return f;
            warehouseSlotPallets[_stock.Dequeue()] = null;
            SyncWarehouseSlotsFromSim(true);
            Vector3 end = Dispatch;
            foreach (int f in Travel(end.z,end.y,0,Clearance,1.95f)) yield return f;
            foreach (int f in Travel(end.z,end.y,end.x,Clearance,1.05f)) yield return f;
            foreach (int f in Travel(end.z,end.y,end.x,0,.20f)) yield return f;
            _platform.SetParent(_rack,true);
            foreach (int f in Travel(end.z,end.y,end.x,ForkClear,.16f)) yield return f;
            foreach (int f in Travel(end.z,end.y,0,ForkClear,.93f)) yield return f;
            Vector3 closed = shippingGate.localPosition;
            foreach (int f in Move(.39f, t=>shippingGate.localPosition = closed + Vector3.up * (.58f*t))) yield return f;
            foreach (int f in Roll(_platform, end + Vector3.right*1.52f, 1.18f)) yield return f;
            foreach (int f in Move(.39f, t=>shippingGate.localPosition = closed + Vector3.up * (.58f*(1-t)))) yield return f;
            Destroy(_platform.gameObject);
            _platform = null;
        }
    }
}
