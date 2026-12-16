using UnityEngine;

namespace ClubHub
{
    internal static class ClubHubMusic
    {
        static readonly string[] tracks = { "ClubHubAmbient", "ClubHubRainlight", "ClubHubNightSky", "ClubHubPortalMusic" };
        static readonly string[] titles = { "Quiet Loft", "Rainlight", "Night Sky", "Portal Music" };
        static AudioSource source;
        static int selection = -1;

        internal static string Label => selection < 0 ? "Music: Off" : "Music: " + titles[selection];

        internal static void Cycle()
        {
            selection = selection == tracks.Length - 1 ? -1 : selection + 1;
            if (selection < 0)
            {
                if (source) source.Stop();
                return;
            }

            var clip = Resources.Load<AudioClip>(tracks[selection]);
            if (!clip)
            {
                selection = -1;
                return;
            }

            if (!source)
            {
                var player = new GameObject("ClubHub music");
                Object.DontDestroyOnLoad(player);
                source = player.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.volume = .45f;
                source.spatialBlend = 0f;
            }

            source.clip = clip;
            source.Play();
        }
    }
}
