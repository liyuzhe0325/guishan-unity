using System;

namespace Guishan.Shared
{
    [Serializable]
    public struct GameTime : IComparable<GameTime>, IEquatable<GameTime>
    {
        public int Day;
        public int Shichen;
        public int Ke;

        private static readonly string[] ShichenNames =
        {
            "Zi", "Chou", "Yin", "Mao", "Chen", "Si",
            "Wu", "Wei", "Shen", "You", "Xu", "Hai"
        };

        public GameTime(int day, int shichen, int ke)
        {
            Day = day < 1 ? 1 : day;
            Shichen = shichen;
            Ke = ke;
            Normalize();
        }

        public GameTime(int shichen, int ke) : this(1, shichen, ke)
        {
        }

        private void Normalize()
        {
            if (Ke >= 4)
            {
                Shichen += Ke / 4;
                Ke %= 4;
            }
            else if (Ke < 0)
            {
                int borrow = (-Ke + 3) / 4;
                Shichen -= borrow;
                Ke = (Ke + borrow * 4) % 4;
            }

            if (Shichen >= 12)
            {
                Day += Shichen / 12;
                Shichen %= 12;
            }
            else if (Shichen < 0)
            {
                int borrow = (-Shichen + 11) / 12;
                Day -= borrow;
                Shichen = (Shichen + borrow * 12) % 12;
                if (Day < 1)
                {
                    Day = 1;
                    Shichen = 0;
                    Ke = 0;
                }
            }
        }

        public GameTime AddKe(int keCount) => new GameTime(Day, Shichen, Ke + keCount);
        public GameTime AddShichen(int shichenCount) => new GameTime(Day, Shichen + shichenCount, Ke);
        public GameTime AddDays(int days) => new GameTime(Day + days, Shichen, Ke);
        public int ToTotalKe() => (Day - 1) * 48 + Shichen * 4 + Ke;
        public string ToIdString() => $"{Day}d_{Shichen}s_{Ke}k";
        public override string ToString() => $"Day {Day} - {ShichenNames[Shichen]} - Ke {Ke}";

        public int CompareTo(GameTime other) => ToTotalKe().CompareTo(other.ToTotalKe());
        public bool Equals(GameTime other) => Day == other.Day && Shichen == other.Shichen && Ke == other.Ke;
        public override bool Equals(object obj) => obj is GameTime other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Day, Shichen, Ke);

        public static bool operator ==(GameTime lhs, GameTime rhs) => lhs.Equals(rhs);
        public static bool operator !=(GameTime lhs, GameTime rhs) => !lhs.Equals(rhs);
        public static bool operator <(GameTime lhs, GameTime rhs) => lhs.CompareTo(rhs) < 0;
        public static bool operator >(GameTime lhs, GameTime rhs) => lhs.CompareTo(rhs) > 0;
        public static bool operator <=(GameTime lhs, GameTime rhs) => lhs.CompareTo(rhs) <= 0;
        public static bool operator >=(GameTime lhs, GameTime rhs) => lhs.CompareTo(rhs) >= 0;
        public static int operator -(GameTime lhs, GameTime rhs) => lhs.ToTotalKe() - rhs.ToTotalKe();
    }
}
