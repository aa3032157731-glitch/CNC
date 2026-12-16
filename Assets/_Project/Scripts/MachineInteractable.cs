using System.Collections.Generic;
using UnityEngine;

namespace CNC.DigitalTwin
{
    /// <summary>为工位提供点选与高亮能力，通过复用叠加网格避免修改原材质。</summary>
    public class MachineInteractable : MonoBehaviour
    {
        public int stationIndex;
        public string displayName;
        public Transform highlightRoot;
        [Tooltip("Skip global cyan Fresnel shell overlay (e.g. for ST-03 which uses per-assembly PBR focus highlights).")]
        public bool disableMeshOverlay;

        private readonly List<GameObject> _overlayObjects = new List<GameObject>();
        private bool _overlaysBuilt;
        private bool _isHovered;
        private bool _isSelected;
        private Material _hoverMat;
        private Material _selectMat;

        public void SetHighlightMaterials(Material hoverMat, Material selectMat)
        {
            _hoverMat = hoverMat;
            _selectMat = selectMat;
            RefreshVisual();
        }

        public void SetHovered(bool hovered)
        {
            if (_isHovered == hovered) return;
            _isHovered = hovered;
            RefreshVisual();
        }

        public void SetSelected(bool selected)
        {
            if (_isSelected == selected) return;
            _isSelected = selected;
            RefreshVisual();
        }

        private void RefreshVisual()
        {
            if (disableMeshOverlay) return;
            bool show = _isHovered || _isSelected;
            if (!show)
            {
                for (int i = 0; i < _overlayObjects.Count; i++)
                    if (_overlayObjects[i] != null) _overlayObjects[i].SetActive(false);
                return;
            }

            if (!_overlaysBuilt) BuildOverlays();

            Material mat = _isSelected ? _selectMat : _hoverMat;
            for (int i = 0; i < _overlayObjects.Count; i++)
            {
                if (_overlayObjects[i] == null) continue;
                _overlayObjects[i].SetActive(true);
                if (mat != null)
                {
                    var mr = _overlayObjects[i].GetComponent<MeshRenderer>();
                    if (mr != null) mr.sharedMaterial = mat;
                }
            }
        }

        private void BuildOverlays()
        {
            _overlaysBuilt = true;
            Transform root = highlightRoot != null ? highlightRoot : transform;
            var filters = root.GetComponentsInChildren<MeshFilter>(false);

            // 限制每台设备叠加的网格数量，以控制绘制开销
            int count = 0;
            foreach (var mf in filters)
            {
                if (count >= 24) break;
                if (mf == null || mf.sharedMesh == null) continue;
                var srcMr = mf.GetComponent<MeshRenderer>();
                if (srcMr == null || !srcMr.enabled) continue;
                string gname = mf.gameObject.name;
                if (gname.Contains("__HighlightOverlay") || gname.Contains("Beacon") || gname.Contains("Plane")) continue;
                // 排除地面触发薄片，避免高亮覆盖整片地面
                if (srcMr.bounds.size.y < 0.35f) continue;

                var ov = new GameObject("__HighlightOverlay");
                ov.transform.SetParent(mf.transform, false);
                ov.transform.localPosition = Vector3.zero;
                ov.transform.localRotation = Quaternion.identity;
                ov.transform.localScale = Vector3.one * 1.003f;
                ov.layer = LayerMask.NameToLayer("Ignore Raycast");

                var omf = ov.AddComponent<MeshFilter>();
                omf.sharedMesh = mf.sharedMesh;
                var omr = ov.AddComponent<MeshRenderer>();
                omr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                omr.receiveShadows = false;
                omr.sharedMaterial = _selectMat != null ? _selectMat : _hoverMat;
                ov.SetActive(false);
                _overlayObjects.Add(ov);
                count++;
            }
        }
    }
}
