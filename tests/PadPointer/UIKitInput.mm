#import "ipad_pointer.mm"
#include <cstdio>

static UIView *surface;
static UIGestureRecognizerState phase;
static CGPoint location, translation;
@interface MockHover : UIHoverGestureRecognizer
@end
@implementation MockHover
- (UIView *)view {
    return surface;
}
- (UIGestureRecognizerState)state {
    return phase;
}
- (CGPoint)locationInView:(UIView *)view {
    return location;
}
@end
@interface MockClick : STS2PadClick
@end
@implementation MockClick
- (UIView *)view {
    return surface;
}
- (UIGestureRecognizerState)state {
    return phase;
}
@end
@interface MockPan : UIPanGestureRecognizer
@end
@implementation MockPan
- (UIView *)view {
    return surface;
}
- (UIGestureRecognizerState)state {
    return phase;
}
- (CGPoint)locationInView:(UIView *)view {
    return location;
}
- (CGPoint)translationInView:(UIView *)view {
    return translation;
}
@end

#define CHECK(cond)                                                                                          \
    do {                                                                                                     \
        if (!(cond)) {                                                                                       \
            printf("FAIL at line %d: %s\n", __LINE__, #cond);                                                \
            return 1;                                                                                        \
        }                                                                                                    \
    } while (0)
int main() {
    @autoreleasepool {
        surface = [[UIView alloc] initWithFrame:CGRectMake(0, 0, 1032, 1376)];
        surface.contentScaleFactor = 2;
        STS2InstallPadPointer(surface);
        if (!pointer) {
            // A standalone simulator process may lack the app scene’s iPad trait.
            pointer = [[STS2PadPointer alloc] initWithView:surface];
        }
        CHECK(surface.gestureRecognizers.count == 4);
        UIHoverGestureRecognizer *hover = (UIHoverGestureRecognizer *)surface.gestureRecognizers[0];
        UIPanGestureRecognizer *pan = (UIPanGestureRecognizer *)surface.gestureRecognizers[1];
        UIHoverGestureRecognizer *pencil = (UIHoverGestureRecognizer *)surface.gestureRecognizers[2];
        STS2PadClick *click = (STS2PadClick *)surface.gestureRecognizers[3];
        CHECK([pencil.allowedTouchTypes isEqualToArray:@[ @(UITouchTypePencil) ]]);
        CHECK([click.allowedTouchTypes isEqualToArray:@[ @(UITouchTypeIndirectPointer) ]]);
        CHECK(click.delaysTouchesBegan && click.cancelsTouchesInView);
        CHECK([hover.allowedTouchTypes containsObject:@(UITouchTypeIndirectPointer)]);
        CHECK(!pan.allowedTouchTypes.count && (pan.allowedScrollTypesMask & UIScrollTypeMaskContinuous));
        CHECK(!pan.cancelsTouchesInView && !hover.cancelsTouchesInView);
        float x, y, dx, dy;
        MockHover *h = [MockHover new];
        MockPan *p = [MockPan new];
        phase = UIGestureRecognizerStateBegan;
        location = CGPointMake(2, 3);
        [pointer hover:h];
        phase = UIGestureRecognizerStateChanged;
        location = CGPointMake(120.5, 344);
        [pointer hover:h];
        CHECK(sts2_pointer_read(&x, &y, &dx, &dy) == Moved && x == 241 && y == 688);
        CHECK(!sts2_pointer_read(&x, &y, &dx, &dy));
        phase = UIGestureRecognizerStateBegan;
        translation = CGPointMake(-2, 4);
        [pointer scroll:p];
        phase = UIGestureRecognizerStateChanged;
        translation = CGPointMake(7, -10);
        [pointer scroll:p];
        CHECK(sts2_pointer_read(&x, &y, &dx, &dy) == (Moved | Scrolled) && dx == 7 && dy == -10 && x == 241 &&
              y == 688);
        translation = CGPointMake(7, -19);
        [pointer scroll:p];
        phase = UIGestureRecognizerStateEnded;
        [pointer scroll:p];
        CHECK(sts2_pointer_read(&x, &y, &dx, &dy) == Scrolled && dx == 0 && dy == -9);
        [pointer hover:h];
        CHECK(sts2_pointer_read(&x, &y, &dx, &dy) == Exited);
        CHECK(sts2_pointer_read(&x, &y, &dx, &dy) == 0);
        surface.contentScaleFactor = 1;
        phase = UIGestureRecognizerStateBegan;
        [pointer hover:h];
        CHECK(sts2_pointer_read(&x, &y, &dx, &dy) == Moved && x == 120.5 && y == 344);
        [pointer scroll:p];
        phase = UIGestureRecognizerStateCancelled;
        [pointer scroll:p];
        CHECK(sts2_pointer_read(&x, &y, &dx, &dy) == Moved && dx == 0 && dy == 0);
        phase = UIGestureRecognizerStateBegan;
        [pointer scroll:p];
        STS2ResetPadPointer();
        CHECK(sts2_pointer_read(&x, &y, &dx, &dy) == Exited && dx == 0 && dy == 0);
        h.allowedTouchTypes = pencil.allowedTouchTypes;
        phase = UIGestureRecognizerStateBegan;
        [pointer hover:h];
        CHECK(sts2_pointer_read(&x, &y, &dx, &dy) == (Moved | Pencil));
        MockClick *c = [[MockClick alloc] initWithTarget:pointer action:@selector(click:)];
        c.point = CGPointMake(33, 50);
        [pointer click:c];
        phase = UIGestureRecognizerStateChanged;
        c.point = CGPointMake(40, 70);
        [pointer click:c];
        c.point = CGPointMake(41, 73);
        [pointer click:c];
        phase = UIGestureRecognizerStateEnded;
        [pointer click:c];
        CHECK(sts2_pointer_read(&x, &y, &dx, &dy) == Down && x == 33);
        CHECK(sts2_pointer_read(&x, &y, &dx, &dy) == Drag && x == 41 && y == 73);
        CHECK(sts2_pointer_read(&x, &y, &dx, &dy) == Up && x == 41);
        CHECK(!sts2_pointer_read(&x, &y, &dx, &dy));
        phase = UIGestureRecognizerStateBegan;
        c.modifiers = Secondary;
        [pointer click:c];
        CHECK(sts2_pointer_read(&x, &y, &dx, &dy) == (Down | Secondary));
        STS2ResetPadPointer();
        CHECK(sts2_pointer_read(&x, &y, &dx, &dy) == Cancel);
        phase = UIGestureRecognizerStateEnded;
        [pointer click:c];
        CHECK(sts2_pointer_read(&x, &y, &dx, &dy) == Exited);
        CHECK(!sts2_pointer_read(&x, &y, &dx, &dy));
        printf("PASS primary and secondary buttons, ordered clicks, drag coalescing and lost focus\n");
        printf("PASS UIKit recognizers, coalesced Pencil and trackpad hover, zoom scales, incremental pan, "
               "exit, cancel and reset\n");
        return 0;
    }
}
