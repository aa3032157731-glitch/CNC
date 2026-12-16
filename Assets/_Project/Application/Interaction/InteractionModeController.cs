using System;

namespace CNC.DigitalTwin
{
    public enum InteractionMode { Factory, Training, Tour, Journey }

    /// <summary>单一交互模式。镜头关注的工位与实训接管的工位分开，防止巡检产生学习记录。</summary>
    public sealed class InteractionModeController
    {
        public InteractionMode Mode { get; private set; }
        public int Station { get; private set; } = -1;
        public int TrainingStation => Mode == InteractionMode.Training ? Station : -1;
        public int JourneyStation => Mode == InteractionMode.Journey ? Station : -1;
        public event Action<InteractionMode, int> Changed;

        /// <summary>一次性切换相机、拾取、铭牌和总览的归属。未挂全厂组件的编辑器预览也复用这套策略。</summary>
        internal static void Activate(InteractionMode mode, int station, CameraRigManager rig,
            MachineRaycaster picker, DigitalTwinHUD dashboard, bool detailed = true)
        {
            bool overlay = mode == InteractionMode.Training || mode == InteractionMode.Journey;
            bool ownsCamera = overlay && detailed;
            if (rig != null)
            {
                if (overlay) rig.SetRoofCutaway(false);
                rig.ExternalCameraControl = ownsCamera;
            }
            if (picker != null) picker.SuppressPicking = ownsCamera;
            WorldStationMarker.GlobalSuppress = overlay;
            if (dashboard != null) dashboard.SetSingleMachineOverlayActive(overlay);
            SimulationState.Instance?.Interaction.Set(mode, station);
        }

        internal void Set(InteractionMode mode, int station = -1)
        {
            if (mode == InteractionMode.Factory) station = -1;
            if (Mode == mode && Station == station) return;
            Mode = mode;
            Station = station;
            Changed?.Invoke(mode, station);
        }
    }
}
