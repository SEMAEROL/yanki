using UnityEngine;

namespace Yanki
{
    /// <summary>Kimin sözü daha önemli? Aşağıdaki, yukarıdakinden önce gelir.</summary>
    public enum VoiceRank { Letter, Chat, Shout, Story, Urgent }

    /// <summary>
    /// Söz hakkı. Oyunda aynı anda yalnız bir kişi konuşur: hikâye, bekçi, köylü, mektup okuyan ses ve Defne'nin
    /// seslenmesi konuşmadan önce buradan izin alır. Söz doluysa bekler; yalnız mektup okuma yarıda kesilebilir,
    /// bir de acil haber (sel) herkesi susturur.
    /// </summary>
    public static class VoiceFloor
    {
        const float Breath = 0.2f;                       // iki kişinin sözü arasındaki soluk
        static AudioSource holder;
        static VoiceRank rank;
        static float until;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void StartFresh() { holder = null; until = 0f; }

        /// <summary>Şu an kimse konuşmuyor.</summary>
        public static bool Free => !holder || Time.time >= until;

        public static bool Holds(AudioSource source) => !Free && holder == source;

        public static bool Allows(VoiceRank who) =>
            Free || who == VoiceRank.Urgent || (rank == VoiceRank.Letter && who >= VoiceRank.Shout);

        /// <summary>Sözü alır; o sırada konuşan varsa susar.</summary>
        public static void Take(AudioSource source, VoiceRank who, float seconds)
        {
            if (!Free && holder != source) holder.Stop();
            holder = source;
            rank = who;
            until = Time.time + seconds + Breath;
        }

        /// <summary>Sözü yarıda bırakanın yeri hemen boşalır.</summary>
        public static void Release(AudioSource source) { if (holder == source) until = 0f; }
    }
}
