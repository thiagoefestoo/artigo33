namespace Artigo33.Combat
{
    // Local prediction only. No damage or persistent inventory writes.
    public interface IWeaponState
    {
        int Loaded { get; }
        int Reserve { get; }
        bool Reloading { get; }
        bool TryFire(double now);
        bool TryReload(double now);
        void Tick(double now);
    }

    public sealed class LocalAmmo : IWeaponState
    {
        readonly int capacity;
        readonly double interval, duration;
        double readyAt;
        public int Loaded { get; private set; }
        public int Reserve { get; private set; }
        public bool Reloading { get; private set; }

        public LocalAmmo(int capacity, int reserve, double interval, double duration)
        {
            Loaded = this.capacity = capacity;
            Reserve = reserve;
            this.interval = interval;
            this.duration = duration;
        }

        public bool TryFire(double now)
        {
            if (Reloading || Loaded == 0 || now < readyAt) return false;
            Loaded--;
            readyAt = now + interval;
            return true;
        }

        public bool TryReload(double now)
        {
            if (Reloading || Loaded == capacity || Reserve == 0 || now < readyAt) return false;
            Reloading = true;
            readyAt = now + duration;
            return true;
        }

        public void Tick(double now)
        {
            if (!Reloading || now < readyAt) return;
            int transfer = System.Math.Min(capacity - Loaded, Reserve);
            Reserve -= transfer;
            Loaded += transfer;
            Reloading = false;
        }
    }
}
