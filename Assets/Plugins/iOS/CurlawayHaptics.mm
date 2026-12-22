#import <UIKit/UIKit.h>

// Kept between taps: a generator made fresh for each one adds a noticeable delay.
static UIImpactFeedbackGenerator *generator = nil;

extern "C" void CurlawayImpact(float intensity)
{
    if (generator == nil)
        generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
    [generator impactOccurredWithIntensity:intensity];
    [generator prepare];
}
