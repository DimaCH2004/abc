using System;
using System.Threading;
using System.Threading.Tasks;


namespace Green_light_red_light
{
    public class Player
    {
        private readonly LightController _light;
        private readonly Random _random;
        private readonly object _lock = new object();

        private int _bonusPoints;
        private bool _isInvincible;
        private string _phaseName;

        public Guid Id { get; }
        public string Name { get; }
        public int Position { get; private set; }
        public bool IsDead { get; private set; }
        public bool Finished { get; private set; }
        public int Rank { get; set; }
        public int PhaseScore { get; set; }
        public CancellationToken PlayerToken { get; set; }

        public event PlayerStatusChanged StatusChanged;

        public Player(string name, LightController light, Random random)
        {
            Id = Guid.NewGuid();
            Name = name;
            _light = light;
            _random = random;
        }

        public void ResetForPhase(int target)
        {
            Position = 0;
            Finished = false;
            IsDead = false;
            Rank = 0;
            PhaseScore = 0;
            _phaseName = "Target" + target;
        }

        public async Task RunAsync(int target, CancellationToken token)
        {
            PlayerToken = token;

            while (!token.IsCancellationRequested && !IsDead && Position < target)
            {
                try
                {
                    await Task.Delay(500, token);
                }
                catch
                {
                }

                if (token.IsCancellationRequested)
                    break;

                if (_light.CurrentColor == LightColor.Red)
                {
                    Kill();
                    break;
                }

                int step;
                lock (_lock)
                {
                    step = _random.Next(1, 6);
                }

                Position += step;
                PhaseScore += step;

                if (Position >= target)
                {
                    Finished = true;
                    OnStatusChanged();
                    break;
                }

                OnStatusChanged();
            }
        }

        public void Kill()
        {
            if (IsDead) return;
            IsDead = true;
            Finished = false;
            OnStatusChanged();
        }

        protected virtual void OnStatusChanged()
        {
            var handler = StatusChanged;
            if (handler != null)
                handler(this);
        }

        public override string ToString()
        {
            return $"{Name} [{Position}] {(IsDead ? "DEAD" : (Finished ? "FINISHED" : "RUNNING"))}";
        }
    }

}
