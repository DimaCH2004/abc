using System;
using System.Threading;


namespace Green_light_red_light
{
    public class LightController
    {
        private Thread _thread;
        private bool _running;
        private readonly Random _random = new Random();
        private readonly object _lock = new object();
        private int _tickCounter;
        private bool _isPaused;

        public event Action<LightColor> LightChanged;

        public LightColor CurrentColor { get; private set; } = LightColor.Green;

        public void Start()
        {
            if (_thread != null && _thread.IsAlive) return;
            _running = true;
            _thread = new Thread(RunLoop);
            _thread.IsBackground = true;
            _thread.Start();
        }

        public void Stop()
        {
            _running = false;
        }

        private void RunLoop()
        {
            while (_running)
            {
                if (_isPaused)
                {
                    Thread.Sleep(200);
                    continue;
                }

                int delay = _random.Next(1000, 3000);
                Thread.Sleep(delay);

                lock (_lock)
                {
                    CurrentColor = CurrentColor == LightColor.Red ? LightColor.Green : LightColor.Red;
                    _tickCounter++;
                }

                var handler = LightChanged;
                if (handler != null)
                    handler(CurrentColor);
            }
        }
    }
}
