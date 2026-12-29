using System;
using System.Collections.Generic;
using UnityEngine;
using BepInEx.Logging;
using KKAPI;
using KKAPI.Chara;
using ExtensibleSaveFormat;
using MessagePack;
using System.Collections;
using KKAPI.Utilities;

namespace EditFangs
{
    public class EditFangsController : CharaCustomFunctionController
    {
        internal static ManualLogSource Logger = EditFangsPlugin.Logger;

        internal Vector3[] fangsBaseVertices = new Vector3[42];
        internal Vector3[] fangsBaseNormals = new Vector3[42];
        private bool registered = false;
        public FangData fangData = new FangData();
        private int[] tips = new int[2];
        private int[] rotp = new int[2];
        private int headID = -1;

        protected override void Start()
        {
            base.Start();
            registerFangs();
        }

        internal void registerFangs()
        {
            if (ChaControl == null || ChaControl.fileFace == null) return;

            GameObject fangs = GetFangsObj();
            SkinnedMeshRenderer smr = fangs != null ? fangs.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            Mesh mesh = smr != null ? smr.sharedMesh : null;
            if (mesh == null) return;

            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            if (vertices == null || normals == null || vertices.Length != 42 || normals.Length != 42)
            {
                registered = false;
                headID = -1;
                return;
            }

            int currentHeadId = ChaControl.fileFace.headId;
            if (currentHeadId != headID || !registered)
            {
                float lowestY = 100;
                List<int> tipI = new List<int>();
                int rotp0 = 0;
                int rotp1 = 0;

                for (int i = 0; i < vertices.Length; i++)
                {
                    if (vertices[i].y < lowestY) lowestY = vertices[i].y;
                }
                for (int i = 0; i < vertices.Length; i++)
                {
                    if (vertices[i].y == lowestY) tipI.Add(i);
                    if (vertices[i] == new Vector3(-0.007559223f, 0.01637148f, 0.08396365f)) rotp0 = i;
                    if (vertices[i] == new Vector3(0.007559223f, 0.01637148f, 0.08396365f)) rotp1 = i;
                }

                if (tipI.Count >= 2)
                {
                    for (int i = 0; i < 42; i++)
                    {
                        fangsBaseVertices[i] = vertices[i];
                        fangsBaseNormals[i] = normals[i];
                    }
                    rotp[0] = rotp0;
                    rotp[1] = rotp1;
                    tips[0] = tipI[0];
                    tips[1] = tipI[1];
                    headID = currentHeadId;
                }
                else
                {
                    registered = false;
                    headID = -1;
                    return;
                }
            }

            registered = true;
        }

        protected override void OnCardBeingSaved(GameMode currentGameMode)
        {
            if (fangData == null || fangData.IsDefault())
            {
                SetExtendedData(null);
            }
            else
            {
                PluginData data = new PluginData();

                data.data.Add("fangData", MessagePackSerializer.Serialize<FangData>(fangData));

                Logger.LogDebug($"Saving extended data for {(ChaControl != null && ChaControl.chaFile != null && ChaControl.chaFile.parameter != null ? ChaControl.chaFile.parameter.fullname : string.Empty)}: ({fangData.scaleL} | {fangData.spacingL} | {fangData.scaleR} | {fangData.spacingR})");

                SetExtendedData(data);
            }
        }

        protected override void OnReload(GameMode currentGameMode, Boolean maintainState)
        {
            if (fangData == null) fangData = new FangData();

            var data = GetExtendedData();
            if (data == null)
            {
                fangData.Reset();
                return;
            }

            GameObject fangs = GetFangsObj();
            SkinnedMeshRenderer smr = fangs != null ? fangs.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            Mesh mesh = smr != null ? smr.sharedMesh : null;

            if (mesh == null)
            {
                Logger.LogDebug($"Failed to load extended data for {(ChaControl != null && ChaControl.chaFile != null && ChaControl.chaFile.parameter != null ? ChaControl.chaFile.parameter.fullname : string.Empty)} - mesh not found");
                return;
            }

            registerFangs();

            Logger.LogDebug($"Loading extended data for {(ChaControl != null && ChaControl.chaFile != null && ChaControl.chaFile.parameter != null ? ChaControl.chaFile.parameter.fullname : string.Empty)}");

            // clone the loaded mesh to make sure that it's mesh is not shared with other characters
            smr.sharedMesh = (Mesh)Instantiate(mesh);

            if (data.data != null && data.data.TryGetValue("fangData", out var fangDataSerialised) && fangDataSerialised is byte[] fangBytes)
            {
                fangData = MessagePackSerializer.Deserialize<FangData>(fangBytes) ?? fangData;
            }
            else
            {
                fangData.Reset();
            }

            if (isActiveAndEnabled) StartCoroutine(fixFangAdjustmentCo());
        }

        /// <summary>
        /// Adjusts the fang's mesh according to the parameters
        /// </summary>
        /// <param name="scaleL">Length of the left fang [0 ; 1]</param>
        /// <param name="spacingL">Spacing of the left fang [0 ; 1.3]</param>
        /// <param name="scaleR">Length of the right fang [0 ; 1]</param>
        /// <param name="spacingR">Spacing of the right fang [0 ; 1.3]</param>
        /// <param name="readjust">Whenever the fang should be adjusted twice (fixes glitchy rotation)</param>
        public void adjustFang(float scaleL, float spacingL, float scaleR, float spacingR, bool readjust = false)
        {
            if (!registered) return;

            GameObject fangs = GetFangsObj();
            SkinnedMeshRenderer smr = fangs != null ? fangs.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            Mesh mesh = smr != null ? smr.sharedMesh : null;
            if (mesh == null) return;

            Vector3[] meshVertices = mesh.vertices;
            if (meshVertices == null || meshVertices.Length != 42) return;

            if (KoikatuAPI.GetCurrentGameMode() != GameMode.Maker) //dont spam the log to hard
            {
                Logger.LogDebug($"adjusting {(ChaControl != null && ChaControl.chaFile != null && ChaControl.chaFile.parameter != null ? ChaControl.chaFile.parameter.fullname : string.Empty)}: ({scaleL} | {spacingL} | {scaleR} | {spacingR})");
            }

            var vertices = new Vector3[42];
            var normals = new Vector3[42];

            // special factors used to move and rotate the fang according to the spacing
            float spacingModL = (float)Math.Cos(spacingL * Math.PI / 2) * (float)((spacingL <= 1f) ? 1 : 2.3);
            float spacingModR = (float)Math.Cos(spacingR * Math.PI / 2) * (float)((spacingR <= 1f) ? 1 : 2.3);

            // point around which the left fang rotates
            Vector3 rotationPointL = meshVertices[rotp[0]] * 0.99f;
            // left rotation
            Quaternion rotateL = Quaternion.Euler(0, spacingModL * 30, 0);

            // point around which the rigth fang rotates
            Vector3 rotationPointR = meshVertices[rotp[1]] * 0.99f;
            // right rotation
            Quaternion rotateR = Quaternion.Euler(0, spacingModR * -30, 0);

            // calculation
            for (int i = 0; i < meshVertices.Length; i++)
            {
                normals[i] = new Vector3(fangsBaseNormals[i].x, fangsBaseNormals[i].y, fangsBaseNormals[i].z);
                if (i >= 21) // right fang
                {
                    // set vector
                    vertices[i] = new Vector3(fangsBaseVertices[i].x, fangsBaseVertices[i].y, fangsBaseVertices[i].z);
                    // position
                    vertices[i].x = vertices[i].x - 0.01f * (1 - spacingR);
                    vertices[i].y = vertices[i].y - 0.001f * spacingModR;
                    vertices[i].z = vertices[i].z + 0.0014f * spacingModR;
                    // rotation
                    vertices[i] = rotationPointR + rotateR * (vertices[i] - rotationPointR);
                    normals[i] = rotateR * normals[i];

                    if (i == tips[1]) // fang tip length
                    {
                        vertices[i].y = vertices[i].y + 0.01f * (0.1f - scaleR);
                        vertices[i].z = vertices[i].z + 0.002f * (0.1f - scaleR);
                    }
                }
                else // left fang
                {
                    // set vector
                    vertices[i] = new Vector3(fangsBaseVertices[i].x, fangsBaseVertices[i].y, fangsBaseVertices[i].z);
                    // postition
                    vertices[i].x = vertices[i].x + 0.01f * (1 - spacingL);
                    vertices[i].y = vertices[i].y - 0.001f * spacingModL;
                    vertices[i].z = vertices[i].z + 0.0014f * spacingModL;
                    // rotation
                    vertices[i] = rotationPointL + rotateL * (vertices[i] - rotationPointL);
                    normals[i] = rotateL * normals[i];

                    if (i == tips[0]) // fang tip length
                    {
                        vertices[i].y = vertices[i].y + 0.01f * (0.1f - scaleL);
                        vertices[i].z = vertices[i].z + 0.002f * (0.1f - scaleL);
                    }
                }
            }

            mesh.vertices = vertices;
            mesh.normals = normals;
            smr.sharedMesh = mesh;

            // set fangData
            fangData.scaleL = scaleL;
            fangData.scaleR = scaleR;
            fangData.spacingL = spacingL;
            fangData.spacingR = spacingR;

            // readjust (because my math sucks)
            if (readjust)
                adjustFang(fangData);
        }
        /// <summary>
        /// Adjusts the fang's mesh according to the passed FangData
        /// </summary>
        /// <param name="newFangData">FangData containing the 4 parameteres</param>
        /// <param name="readjust">Whenever the fang should be adjusted twice (fixes glitchy rotation)</param>
        public void adjustFang(FangData newFangData, bool readjust = false)
        {
            if (newFangData == null) return;
            adjustFang(newFangData.scaleL, newFangData.spacingL, newFangData.scaleR, newFangData.spacingR, readjust);
        }

        IEnumerator fixFangAdjustmentCo()
        {
            yield return CoroutineUtils.WaitForEndOfFrame;
            yield return CoroutineUtils.WaitForEndOfFrame;
            // Brute force needed to make the algorithm convene on a point after a major value change
            // todo fix the algorithm instead?
            if (!registered) registerFangs();
            adjustFang(fangData, true);
            adjustFang(fangData, true);
            adjustFang(fangData, true);
        }
        /// <summary>
        /// Adjusts the fang's mesh according to the current fangData
        /// </summary>
        public void adjustFang()
        {
            adjustFang(fangData);
        }

        private GameObject GetFangsObj()
        {
            if (ChaControl == null || ChaControl.objHead == null) return null;
            Transform fangsTransform = ChaControl.objHead.transform.Find("N_tonn_face/N_cf_haed/cf_O_canine");
            return fangsTransform != null ? fangsTransform.gameObject : null;
        }
    }
}
