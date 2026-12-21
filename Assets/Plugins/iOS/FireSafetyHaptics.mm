// Short haptic taps for FireSafety.Haptics (Runtime/Platform/Haptics.cs). iOS only.
#import <UIKit/UIKit.h>

extern "C" void FireSafety_Haptic(int style)
{
    UIImpactFeedbackStyle s = style <= 0 ? UIImpactFeedbackStyleLight
                            : style == 1 ? UIImpactFeedbackStyleMedium
                                         : UIImpactFeedbackStyleHeavy;
    UIImpactFeedbackGenerator *generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:s];
    [generator prepare];
    [generator impactOccurred];
}
