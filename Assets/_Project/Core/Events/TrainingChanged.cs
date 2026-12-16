namespace CNC.DigitalTwin
{
    /// <summary>工位最新结果的轻量通知。重练时两个标志都为假。</summary>
    public readonly struct TrainingChanged
    {
        public readonly int Station;
        public readonly bool Learned, Passed;
        internal TrainingChanged(int station, bool learned, bool passed)
        {
            Station = station;
            Learned = learned;
            Passed = passed;
        }
    }
}
