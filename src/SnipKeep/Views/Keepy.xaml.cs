using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SnipKeep.Views
{
    public partial class Keepy : UserControl
    {
        private static readonly Random Random = new Random();
        private readonly System.Windows.Threading.DispatcherTimer _blink = new System.Windows.Threading.DispatcherTimer();

        public Keepy()
        {
            InitializeComponent();
            _blink.Tick += (s, e) => Blink();
            Loaded += (s, e) =>
            {
                ScheduleBlink();
                Wave();
            };
            Unloaded += (s, e) => _blink.Stop();
        }

        /// <summary>A quick friendly wave.</summary>
        public void Wave()
        {
            var rotate = (RotateTransform)Arm.RenderTransform;
            var wave = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(900) };
            wave.KeyFrames.Add(new EasingDoubleKeyFrame(-18, KeyTime.FromPercent(0.2)));
            wave.KeyFrames.Add(new EasingDoubleKeyFrame(10, KeyTime.FromPercent(0.45)));
            wave.KeyFrames.Add(new EasingDoubleKeyFrame(-14, KeyTime.FromPercent(0.7)));
            wave.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(1)));
            rotate.BeginAnimation(RotateTransform.AngleProperty, wave);
        }

        private void Blink()
        {
            var scale = (ScaleTransform)Eyes.RenderTransform;
            var blink = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(180) };
            blink.KeyFrames.Add(new LinearDoubleKeyFrame(0.1, KeyTime.FromPercent(0.5)));
            blink.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromPercent(1)));
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, blink);
            ScheduleBlink();
        }

        private void ScheduleBlink()
        {
            _blink.Stop();
            _blink.Interval = TimeSpan.FromSeconds(3 + Random.NextDouble() * 4);
            _blink.Start();
        }
    }
}
