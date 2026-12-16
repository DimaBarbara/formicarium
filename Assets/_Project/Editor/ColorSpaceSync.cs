using System.IO;
using UnityEditor;
using UnityEngine;

namespace Formicarium.EditorTools
{
    /// <summary>
    /// The game uses Gamma colour space so IMGUI and sprites show the mockups' exact colours
    /// (in Linear space with URP, IMGUI colours come out washed out). If ProjectSettings on disk
    /// says Gamma but an editor that was already open still has Linear in memory, apply Gamma once,
    /// so the editor does not write Linear back. It never overrides a deliberate change in the editor.
    /// </summary>
    [InitializeOnLoad]
    static class ColorSpaceSync
    {
        static ColorSpaceSync()
        {
            EditorApplication.delayCall += Sync;
        }

        static void Sync()
        {
            if (PlayerSettings.colorSpace == ColorSpace.Gamma)
                return;
            const string path = "ProjectSettings/ProjectSettings.asset";
            if (!File.Exists(path) || !File.ReadAllText(path).Contains("m_ActiveColorSpace: 0"))
                return;
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            Debug.Log("Formicarium: switched the editor to Gamma colour space to match ProjectSettings.");
        }
    }
}
