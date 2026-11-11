using System.Windows;
using System.Windows.Media.Animation;

namespace Ordinacija.Helpers
{
    /// <summary>
    /// Animates a GridLength (for example a column width). WPF has no built-in animation for it.
    /// Both ends use the same unit, so animating a star column from 0 to 0.56 changes its share smoothly.
    /// </summary>
    public class GridLengthAnimation : AnimationTimeline
    {
        public static readonly DependencyProperty FromProperty =
            DependencyProperty.Register(nameof(From), typeof(GridLength?), typeof(GridLengthAnimation));

        public static readonly DependencyProperty ToProperty =
            DependencyProperty.Register(nameof(To), typeof(GridLength?), typeof(GridLengthAnimation));

        public static readonly DependencyProperty EasingFunctionProperty =
            DependencyProperty.Register(nameof(EasingFunction), typeof(IEasingFunction), typeof(GridLengthAnimation));

        /// <summary>Start value. When not set, the animation starts from the current value.</summary>
        public GridLength? From
        {
            get => (GridLength?)GetValue(FromProperty);
            set => SetValue(FromProperty, value);
        }

        public GridLength? To
        {
            get => (GridLength?)GetValue(ToProperty);
            set => SetValue(ToProperty, value);
        }

        public IEasingFunction? EasingFunction
        {
            get => (IEasingFunction?)GetValue(EasingFunctionProperty);
            set => SetValue(EasingFunctionProperty, value);
        }

        public override Type TargetPropertyType => typeof(GridLength);

        protected override Freezable CreateInstanceCore() => new GridLengthAnimation();

        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
        {
            var from = From ?? (GridLength)defaultOriginValue;
            var to = To ?? (GridLength)defaultDestinationValue;

            var progress = animationClock.CurrentProgress ?? 0;
            if (EasingFunction != null)
                progress = EasingFunction.Ease(progress);

            return new GridLength(from.Value + (to.Value - from.Value) * progress, to.GridUnitType);
        }
    }
}
