using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>
    /// 一套封闭式装筒仓、一台卸筒龙门。筒纱由装筒仓交给车、夹头和输送线，
    /// 每个交接点仅变更父级，卸货后车辆不再持有该筒。
    /// </summary>
    internal sealed class ST09AgvUnloader
    {
        private const int BatchSize = 6;
        private const float DeckY = 1.10f;
        private const float MagazineY = 3.78f;
        private const float ConeHeight = .3852f;
        private const float CarryY = .985f; // 筒底高于车顶横梁 3.18 / 3.8
        private const float RailY = 1.58f;
        private static readonly Vector3 BeltEntry = new Vector3(0, .717f, -9.25f);
        internal static readonly Vector3 TruckDock = new Vector3(0, 0, -10.50f);
        private readonly ST09_VisionWarehouseAnimator _station;
        private readonly Transform[] _vehicles;
        private readonly Transform[,] _loads;
        private readonly Mesh _coneMesh;
        private readonly Material[] _yarn;
        private readonly Transform _loadingHead, _leftDoor, _rightDoor, _hoist;
        private readonly Transform _traverse, _head, _piston;
        private Vector3 _pickup;
        private int _slot;
        private float _clock;
        private enum Step { Approach, Lower, Lift, Transfer, Place, Retract }
        private Step _step;

        public ST09AgvUnloader(ST09_VisionWarehouseAnimator station, Transform[] vehicles,
            Vector3 loadPoint, Quaternion loadRotation, Transform parent)
        {
            _station = station;
            _vehicles = vehicles;
            _loads = new Transform[vehicles.Length, BatchSize];
            var sample = station.conveyorCones[0];
            _coneMesh = sample.GetComponent<MeshFilter>().sharedMesh;
            _yarn = sample.GetComponent<MeshRenderer>().sharedMaterials;
            // 复用车辆的铸铁、白色喷漆、青绿、警示黄、状态光和机加工钢材。
            var m = vehicles[0].GetComponent<MeshRenderer>().sharedMaterials;
            var loader = Node(parent, "ST08_EnclosedBatchLoader");
            loader.SetPositionAndRotation(loadPoint, loadRotation);
            _loadingHead = Node(loader, "LoadingChuck");
            _hoist = Node(loader, "LoaderLift");
            _leftDoor = Node(loader, "LeftShutter");
            _rightDoor = Node(loader, "RightShutter");
            BuildLoader(loader, m);
            MoveLoader(MagazineY);

            var gantry = Node(station.transform, "ST09_TransferGantry");
            _traverse = Node(gantry, "TravelZ");
            _head = Node(_traverse, "CoreGripper");
            _piston = Node(_traverse, "LiftCylinder");
            BuildGantry(gantry, m);
            PositionHead(Above(BeltEntry));
        }

        private static Vector3 LoadOffset(int index) =>
            new Vector3(index % 2 == 0 ? -.62f : .62f, 0, 1.22f * (1 - index / 2));

        // 初始快照中已有一辆满载车在途中。后续批次只在装筒仓舱门关闭时进入场景。
        public void Load(int vehicle, bool alreadyInTransit)
        {
            for (int i = 0; i < BatchSize; ++i)
            {
                var cone = Node(alreadyInTransit ? _vehicles[vehicle] : _loadingHead, $"AGV_Cone_{vehicle}_{i}");
                cone.localPosition = LoadOffset(i) + (alreadyInTransit ? Vector3.up * DeckY : Vector3.zero);
                cone.localScale = _station.transform.lossyScale;
                cone.gameObject.AddComponent<MeshFilter>().sharedMesh = _coneMesh;
                cone.gameObject.AddComponent<MeshRenderer>().sharedMaterials = _yarn;
                _loads[vehicle, i] = cone;
            }
        }

        public void PositionLoader(int vehicle, float t)
        {
            // 先开闸再下降，落稳后将六筒留在车上，夹具收回后才关闸。
            float opening = 1.34f * (Ramp(t, 0, .13f) - Ramp(t, .87f, 1f));
            _leftDoor.localPosition = Vector3.left * opening;
            _rightDoor.localPosition = Vector3.right * opening;
            float travel = Ramp(t, .14f, .47f) - Ramp(t, .53f, .86f);
            MoveLoader(Mathf.Lerp(MagazineY, DeckY, travel));
            if (t >= .47f && _loads[vehicle, 0].parent == _loadingHead)
            {
                for (int i = 0; i < BatchSize; ++i)
                {
                    var cone = _loads[vehicle, i];
                    cone.SetParent(_vehicles[vehicle], false);
                    cone.localPosition = LoadOffset(i) + Vector3.up * DeckY;
                }
            }
        }

        private void MoveLoader(float height)
        {
            _loadingHead.localPosition = Vector3.up * height;
            float lower = height + 1.84f;
            _hoist.localPosition = Vector3.up * ((lower + 5.74f) * .5f);
            _hoist.localScale = new Vector3(1, 5.74f - lower, 1);
        }

        private static float Ramp(float t, float from, float to) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t));

        private static Vector3 Above(Vector3 local) => new Vector3(local.x, CarryY, local.z);

        // 避免低帧率时从接触前直接跳过交接点。每次必须先抵达精确端点，才可移交。
        private bool Move(Vector3 from, Vector3 to, float seconds, float dt)
        {
            _clock = Mathf.Min(1, _clock + dt / seconds);
            PositionHead(Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, _clock)));
            if (_clock < 1) return false;
            _clock = 0;
            return true;
        }

        public bool Unload(int vehicle, float dt)
        {
            if (!_station.TransferEnabled) return false;
            var item = _loads[vehicle, _slot];
            switch (_step)
            {
                case Step.Approach:
                    _pickup = _station.transform.InverseTransformPoint(item.position);
                    if (Move(Above(BeltEntry), Above(_pickup), .52f, dt)) _step = Step.Lower;
                    break;
                case Step.Lower:
                    if (Move(Above(_pickup), _pickup, .4f, dt))
                    {
                        item.SetParent(_head, true);
                        _step = Step.Lift;
                    }
                    break;
                case Step.Lift:
                    if (Move(_pickup, Above(_pickup), .43f, dt)) _step = Step.Transfer;
                    break;
                case Step.Transfer:
                    if (Move(Above(_pickup), Above(BeltEntry), .6f, dt)) _step = Step.Place;
                    break;
                case Step.Place:
                    if (!_station.CanFeedConveyor) break;
                    if (Move(Above(BeltEntry), BeltEntry, .27f, dt))
                    {
                        if (!_station.TryFeedCone(item)) { _clock = 1; break; }
                        _loads[vehicle, _slot] = null;
                        _step = Step.Retract;
                    }
                    break;
                case Step.Retract:
                    if (!Move(BeltEntry, Above(BeltEntry), .23f, dt)) break;
                    _step = Step.Approach;
                    if (++_slot == BatchSize)
                    {
                        _slot = 0;
                        return true;
                    }
                    break;
            }
            return false;
        }

        private void PositionHead(Vector3 position)
        {
            _traverse.localPosition = Vector3.forward * position.z;
            _head.localPosition = new Vector3(position.x, position.y, 0);
            float bottom = position.y + ConeHeight + .083f;
            _piston.localPosition = new Vector3(position.x, (bottom + RailY) * .5f, 0);
            _piston.localScale = new Vector3(.047f, (RailY - bottom) * .5f, .047f);
        }

        private static Transform Node(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static void Part(Transform parent, Material material, Vector3 center, Vector3 dimensions, bool cylinder = false)
        {
            var go = GameObject.CreatePrimitive(cylinder ? PrimitiveType.Cylinder : PrimitiveType.Cube);
            var collider = go.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            if (cylinder) dimensions.y *= .5f;
            go.transform.localScale = dimensions;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void BuildLoader(Transform frame, Material[] m)
        {
            // 悬臂立柱放在车尾转弯包络线外，舱底用左右两片滑门封闭。
            foreach (float s in new[] { -1f, 1f })
            {
                Part(frame, m[0], new Vector3(s * 1.39f, 2.9f, -3.54f), new Vector3(.27f, 5.8f, .26f));
                Part(frame, m[3], new Vector3(s * 1.39f, .29f, -3.54f), new Vector3(.4f, .58f, .4f));
                Part(frame, m[2], new Vector3(s * 1.39f, 5.81f, -.73f), new Vector3(.28f, .31f, 5.85f));
                Part(frame, m[1], new Vector3(s * 1.36f, 4.63f, 0), new Vector3(.12f, 2.27f, 4.1f));
                Part(frame, m[1], new Vector3(0, 4.63f, s * 2.11f), new Vector3(2.84f, 2.27f, .12f));
                Part(frame, m[2], new Vector3(0, 3.72f, s * 2.18f), new Vector3(2.84f, .13f, .06f));
                Part(_hoist, m[5], new Vector3(0, 0, s * 1.16f), new Vector3(.135f, 1, .135f), true);
            }
            Part(frame, m[0], new Vector3(0, 5.8f, 0), new Vector3(2.84f, .16f, 4.32f));
            Part(_leftDoor, m[0], new Vector3(-.65f, 3.47f, 0), new Vector3(1.30f, .06f, 4.1f));
            Part(_rightDoor, m[0], new Vector3(.65f, 3.47f, 0), new Vector3(1.30f, .06f, 4.1f));
            Part(_loadingHead, m[2], new Vector3(0, 1.76f, 0), new Vector3(1.91f, .16f, 2.98f));
            for (int i = 0; i < BatchSize; ++i)
                Part(_loadingHead, m[5], LoadOffset(i) + Vector3.up * 1.57f, new Vector3(.4f, .22f, .4f), true);
        }

        private void BuildGantry(Transform frame, Material[] m)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                float x = .68f * s;
                Part(frame, m[0], new Vector3(x, .785f, -9.28f), new Vector3(.084f, 1.57f, .1f));
                Part(frame, m[3], new Vector3(x, .072f, -9.28f), new Vector3(.125f, .144f, .135f));
                Part(frame, m[2], new Vector3(x, 1.515f, -9.94f), new Vector3(.104f, .13f, 2.23f));
                Part(frame, m[5], new Vector3(x, 1.59f, -9.94f), new Vector3(.052f, .02f, 2.18f));
                Part(_traverse, m[3], new Vector3(x, 1.635f, 0), new Vector3(.136f, .07f, .19f));
            }
            Part(frame, m[0], new Vector3(0, 1.52f, -8.9f), new Vector3(1.3f, .084f, .085f));
            Part(frame, m[4], new Vector3(0, 1.51f, -8.854f), new Vector3(.75f, .022f, .012f));
            Part(_traverse, m[1], new Vector3(0, 1.63f, 0), new Vector3(1.24f, .102f, .11f));
            Part(_traverse, m[5], new Vector3(0, RailY, 0), new Vector3(.99f, .03f, .09f));
            Part(_piston, m[5], Vector3.zero, new Vector3(1, 2, 1), true);
            Part(_head, m[0], new Vector3(0, ConeHeight + .052f, 0), new Vector3(.124f, .065f, .124f), true);
            Part(_head, m[3], new Vector3(0, ConeHeight + .012f, 0), new Vector3(.102f, .024f, .102f), true);
        }
    }
}
