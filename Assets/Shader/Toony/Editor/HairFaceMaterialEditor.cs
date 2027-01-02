using UnityEditor;
using UnityEngine;

internal static class HairFaceMaterialEditor
{
    private static readonly string[] TypeLabels = { "其他", "头发", "眉眼" };

    internal static void Draw(MaterialEditor editor, MaterialProperty type, MaterialProperty blend,
        MaterialProperty angleStart, MaterialProperty angleEnd)
    {
        EditorGUI.showMixedValue = type.hasMixedValue;
        EditorGUI.BeginChangeCheck();
        int selected = EditorGUILayout.Popup("材质种类", Mathf.Clamp(Mathf.RoundToInt(type.floatValue), 0, 2), TypeLabels);
        if (EditorGUI.EndChangeCheck()) type.floatValue = selected;
        EditorGUI.showMixedValue = false;
        if (type.hasMixedValue || Mathf.RoundToInt(type.floatValue) != 2) return;
        editor.ShaderProperty(blend, blend.displayName);
        editor.ShaderProperty(angleStart, angleStart.displayName);
        editor.ShaderProperty(angleEnd, angleEnd.displayName);
    }

    internal static void Sync(Object[] targets)
    {
        foreach (Object target in targets)
        {
            Material material = target as Material;
            if (material == null) continue;
            int type = Mathf.RoundToInt(material.GetFloat("_HairFaceType"));
            float stencil = type == 1 ? 1 : 0;
            if (!Mathf.Approximately(material.GetFloat("_HairFaceStencilRef"), stencil))
                material.SetFloat("_HairFaceStencilRef", stencil);
            if (material.HasProperty("_HairFaceZWrite"))
            {
                float depthWrite = type == 0 ? 1 : 0;
                if (!Mathf.Approximately(material.GetFloat("_HairFaceZWrite"), depthWrite))
                    material.SetFloat("_HairFaceZWrite", depthWrite);
            }
            if (material.HasProperty("_HairOutlineStencilComp"))
            {
                float comparison = 8;
                float writeMask = 0;
                if (!Mathf.Approximately(material.GetFloat("_HairOutlineStencilComp"), comparison))
                    material.SetFloat("_HairOutlineStencilComp", comparison);
                if (!Mathf.Approximately(material.GetFloat("_HairOutlineStencilWriteMask"), writeMask))
                    material.SetFloat("_HairOutlineStencilWriteMask", writeMask);
            }
            int desiredQueue = type == 1 ? 2400 : type == 2 ? 2490 : -1;
            if (type != 0 && material.renderQueue != desiredQueue) material.renderQueue = desiredQueue;
            if (type == 0 && (material.renderQueue == 2490 || material.renderQueue == 2400)) material.renderQueue = -1;
            bool depthPassEnabled = type == 0;
            if (material.GetShaderPassEnabled("DepthOnly") != depthPassEnabled)
                material.SetShaderPassEnabled("DepthOnly", depthPassEnabled);
        }
    }
}
