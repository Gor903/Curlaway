#import <AppTrackingTransparency/AppTrackingTransparency.h>
#import <UIKit/UIKit.h>

typedef void (*CurlawayAnswered)(void);

static void Ask(CurlawayAnswered answered)
{
    [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {
        // Apple answers on any thread; Unity's scripts run on the main one.
        dispatch_async(dispatch_get_main_queue(), ^{ answered(); });
    }];
}

extern "C" void CurlawayAskTracking(CurlawayAnswered answered)
{
    if (UIApplication.sharedApplication.applicationState == UIApplicationStateActive)
    {
        Ask(answered);
        return;
    }

    // iOS drops the prompt without showing it unless the app is active, and at launch it is not yet.
    __block id observer = [NSNotificationCenter.defaultCenter
        addObserverForName:UIApplicationDidBecomeActiveNotification object:nil queue:NSOperationQueue.mainQueue
        usingBlock:^(NSNotification *note) {
            [NSNotificationCenter.defaultCenter removeObserver:observer];
            observer = nil;
            Ask(answered);
        }];
}
