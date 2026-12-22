// Haptic taps and the audio session for FireSafety (Runtime/Platform/Haptics.cs). iOS only.
#import <UIKit/UIKit.h>
#import <AVFoundation/AVFoundation.h>

// The generators are kept: a new one for every tap wakes the motor late, or not at all when taps follow quickly.
extern "C" void FireSafety_Haptic(int style)
{
    static UIImpactFeedbackGenerator *generators[3] = { nil, nil, nil };
    int i = style <= 0 ? 0 : style == 1 ? 1 : 2;
    if (generators[i] == nil)
    {
        UIImpactFeedbackStyle s = i == 0 ? UIImpactFeedbackStyleLight
                                : i == 1 ? UIImpactFeedbackStyleMedium
                                         : UIImpactFeedbackStyleHeavy;
        generators[i] = [[UIImpactFeedbackGenerator alloc] initWithStyle:s];
    }
    [generators[i] impactOccurred];
    [generators[i] prepare];
}

extern "C" void FireSafety_HapticNotice(int type)
{
    static UINotificationFeedbackGenerator *generator = nil;
    if (generator == nil) generator = [[UINotificationFeedbackGenerator alloc] init];
    [generator notificationOccurred:type == 0 ? UINotificationFeedbackTypeSuccess
                                  : type == 1 ? UINotificationFeedbackTypeWarning
                                              : UINotificationFeedbackTypeError];
    [generator prepare];
}

// "Playback" is not muted by the ring/silent switch; "mix with others" leaves the user's music alone.
extern "C" void FireSafety_PlayInSilentMode()
{
    AVAudioSession *session = [AVAudioSession sharedInstance];
    if ([session.category isEqualToString:AVAudioSessionCategoryPlayback]) return;
    NSError *error = nil;
    [session setCategory:AVAudioSessionCategoryPlayback withOptions:AVAudioSessionCategoryOptionMixWithOthers error:&error];
    if (error == nil) [session setActive:YES error:&error];
    if (error != nil) NSLog(@"[FireSafety] Audio session: %@", error);
}
