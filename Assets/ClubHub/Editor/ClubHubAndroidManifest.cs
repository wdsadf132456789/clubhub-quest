using System.IO;
using UnityEditor.Android;

namespace ClubHub.Editor
{
    // Quest voice chat captures the headset microphone.
    internal sealed class ClubHubAndroidManifest : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest)) return;
            string text = File.ReadAllText(manifest);
            if (text.Contains("android.permission.RECORD_AUDIO")) return;
            int index = text.IndexOf("<application");
            if (index < 0) return;
            text = text.Insert(index, "    <uses-permission android:name=\"android.permission.RECORD_AUDIO\" />\n    ");
            File.WriteAllText(manifest, text);
        }
    }
}
