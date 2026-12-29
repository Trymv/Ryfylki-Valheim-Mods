using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Shows only the model of a built piece somewhere else, and hides the piece itself. The real piece stays, so what
    /// rests on it does not fall while the player is choosing a place.
    /// </summary>
    internal sealed class PieceModelCopy : IDisposable
    {
        private readonly List<Renderer> _hidden = new List<Renderer>();
        private readonly GameObject _model;

        public PieceModelCopy(GameObject original)
        {
            _model = new GameObject("RyfylkiBuildingTools_MovedPiece");
            _model.transform.SetPositionAndRotation(original.transform.position, original.transform.rotation);
            HashSet<Renderer> farAwayModels = new HashSet<Renderer>(original.GetComponentsInChildren<LODGroup>()
                .SelectMany(group => group.GetLODs().Skip(1).SelectMany(level => level.renderers).Except(group.GetLODs().Take(1).SelectMany(level => level.renderers))));
            foreach (Renderer renderer in original.GetComponentsInChildren<Renderer>().Where(renderer => renderer.enabled && !renderer.forceRenderingOff))
            {
                if (!farAwayModels.Contains(renderer))
                {
                    Copy(renderer);
                }

                renderer.forceRenderingOff = true;
                _hidden.Add(renderer);
            }
        }

        public GameObject Model => _model;

        public void Dispose()
        {
            foreach (Renderer renderer in _hidden.Where(renderer => renderer != null))
            {
                renderer.forceRenderingOff = false;
            }

            Object.Destroy(_model);
        }

        private void Copy(Renderer renderer)
        {
            Mesh mesh = MeshOf(renderer);
            if (mesh == null)
            {
                return;
            }

            GameObject part = new GameObject(renderer.name);
            part.transform.SetPositionAndRotation(renderer.transform.position, renderer.transform.rotation);
            part.transform.localScale = renderer.transform.lossyScale;
            part.transform.SetParent(_model.transform, true);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer copy = part.AddComponent<MeshRenderer>();
            copy.sharedMaterials = renderer.sharedMaterials;
            copy.shadowCastingMode = renderer.shadowCastingMode;
        }

        private static Mesh MeshOf(Renderer renderer)
        {
            if (renderer is SkinnedMeshRenderer skinned)
            {
                return skinned.sharedMesh;
            }

            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            return filter == null ? null : filter.sharedMesh;
        }
    }
}
