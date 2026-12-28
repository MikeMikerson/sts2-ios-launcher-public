// Godot 4.5 treats every iOS contact as a finger. Capture only indirect pointer
// clicks before the view sees them. Finger and Pencil contact stay with Godot.
#import <UIKit/UIKit.h>
#import <UIKit/UIGestureRecognizerSubclass.h>
#include <deque>

enum { Moved = 1, Exited = 2, Scrolled = 4, Pencil = 8, Down = 16, Drag = 32, Up = 64,
       Cancel = 128, Secondary = 256, DoubleClick = 512 };

struct PointerSample {
	int flags;
	CGPoint position;
	CGPoint scroll;
};

static CGPoint STS2PixelPoint(UIView *view, CGPoint point) {
	return CGPointMake((point.x - view.bounds.origin.x) * view.contentScaleFactor,
	                   (point.y - view.bounds.origin.y) * view.contentScaleFactor);
}

@interface STS2PadClick : UIGestureRecognizer
@property(nonatomic) CGPoint point;
@property(nonatomic) int modifiers;
@end

@implementation STS2PadClick
- (instancetype)initWithTarget:(id)target action:(SEL)action {
	if ((self = [super initWithTarget:target action:action])) {
		self.allowedTouchTypes = @[@(UITouchTypeIndirectPointer)];
		self.allowedPressTypes = @[];
		// Suppress the duplicate touch even for a very fast tap-to-click.
		self.delaysTouchesBegan = YES;
		self.cancelsTouchesInView = YES;
	}
	return self;
}
- (void)touchesBegan:(NSSet<UITouch *> *)touches withEvent:(UIEvent *)event {
	UITouch *touch = touches.anyObject;
	if (touch.type != UITouchTypeIndirectPointer) {
		self.state = UIGestureRecognizerStateFailed;
		return;
	}
	self.modifiers = (event.buttonMask & UIEventButtonMaskSecondary ? Secondary : 0) |
	                 (touch.tapCount == 2 ? DoubleClick : 0);
	self.point = [touch locationInView:self.view];
	self.state = UIGestureRecognizerStateBegan;
}
- (void)touchesMoved:(NSSet<UITouch *> *)touches withEvent:(UIEvent *)event {
	self.point = [touches.anyObject locationInView:self.view];
	self.state = UIGestureRecognizerStateChanged;
}
- (void)touchesEnded:(NSSet<UITouch *> *)touches withEvent:(UIEvent *)event {
	self.point = [touches.anyObject locationInView:self.view];
	self.state = UIGestureRecognizerStateEnded;
}
- (void)touchesCancelled:(NSSet<UITouch *> *)touches withEvent:(UIEvent *)event {
	self.state = UIGestureRecognizerStateCancelled;
}
@end

@interface STS2PadPointer : NSObject <UIGestureRecognizerDelegate>
- (instancetype)initWithView:(UIView *)view;
- (void)reset;
- (int)readX:(float *)x y:(float *)y dx:(float *)dx dy:(float *)dy;
@end

// One rendering scene. UIKit and the Godot frame callback both run on the main thread.
static STS2PadPointer *pointer;

@implementation STS2PadPointer {
	CGPoint _position, _previousTranslation, _scroll;
	int _pending;
	BOOL _inside, _pressed;
	std::deque<PointerSample> _clicks;
}

- (instancetype)initWithView:(UIView *)view {
	if ((self = [super init])) {
		UIHoverGestureRecognizer *hover = [[UIHoverGestureRecognizer alloc] initWithTarget:self action:@selector(hover:)];
		hover.allowedTouchTypes = @[@(UITouchTypeIndirectPointer)];
		UIHoverGestureRecognizer *pencil = [[UIHoverGestureRecognizer alloc] initWithTarget:self action:@selector(hover:)];
		pencil.allowedTouchTypes = @[@(UITouchTypePencil)];
		UIPanGestureRecognizer *pan = [[UIPanGestureRecognizer alloc] initWithTarget:self action:@selector(scroll:)];
		pan.allowedScrollTypesMask = UIScrollTypeMaskAll;
		pan.allowedTouchTypes = @[];
		for (UIGestureRecognizer *gesture in @[hover, pan, pencil]) {
			gesture.cancelsTouchesInView = NO;
			gesture.delaysTouchesBegan = NO;
			gesture.delaysTouchesEnded = NO;
			gesture.delegate = self;
			[view addGestureRecognizer:gesture];
		}
		STS2PadClick *click = [[STS2PadClick alloc] initWithTarget:self action:@selector(click:)];
		click.delegate = self;
		[view addGestureRecognizer:click];
	}
	return self;
}

- (BOOL)gestureRecognizer:(UIGestureRecognizer *)gesture shouldRecognizeSimultaneouslyWithGestureRecognizer:(UIGestureRecognizer *)other {
	return YES;
}

- (void)reset {
	// Never deliver an old purchase or a held mouse button after resuming.
	BOOL cancel = _pressed || !_clicks.empty();
	_clicks.clear();
	if (cancel) _clicks.push_back({Cancel, _position, CGPointZero});
	_pending = _inside ? Exited : 0;
	_inside = _pressed = NO;
	_scroll = _previousTranslation = CGPointZero;
}

- (void)click:(STS2PadClick *)gesture {
	int flags;
	switch (gesture.state) {
		case UIGestureRecognizerStateBegan: flags = Down | gesture.modifiers; break;
		case UIGestureRecognizerStateChanged: flags = Drag; break;
		case UIGestureRecognizerStateEnded: flags = Up; break;
		default: flags = Cancel; break;
	}
	if (!_pressed && !(flags & Down)) return;
	_pressed = (flags & (Down | Drag)) != 0;
	_pending = 0;
	_scroll = CGPointZero;
	_inside = YES;
	_position = STS2PixelPoint(gesture.view, gesture.point);
	// Only motion may be coalesced. A click can start and end between game frames.
	if (flags == Drag && !_clicks.empty() && _clicks.back().flags == Drag) _clicks.pop_back();
	_clicks.push_back({flags, _position, CGPointZero});
}

- (void)locate:(UIGestureRecognizer *)gesture {
	_position = STS2PixelPoint(gesture.view, [gesture locationInView:gesture.view]);
	_inside = YES;
	_pending = (_pending & Scrolled) | Moved;
}

- (void)hover:(UIHoverGestureRecognizer *)gesture {
	if (_pressed) return;
	if (gesture.state == UIGestureRecognizerStateBegan || gesture.state == UIGestureRecognizerStateChanged) {
		[self locate:gesture];
		if (gesture.allowedTouchTypes.firstObject.integerValue == UITouchTypePencil) _pending |= Pencil;
	} else if (_inside) {
		_pending = Exited;
		_inside = NO;
		_scroll = CGPointZero;
	}
}

- (void)scroll:(UIPanGestureRecognizer *)gesture {
	if (_pressed) return;
	if (gesture.state == UIGestureRecognizerStateCancelled || gesture.state == UIGestureRecognizerStateFailed) {
		_scroll = _previousTranslation = CGPointZero;
		_pending &= ~Scrolled;
		return;
	}
	if (gesture.state == UIGestureRecognizerStateBegan) {
		_previousTranslation = CGPointZero;
		[self locate:gesture];
	}
	if (!_inside) return;
	CGPoint translation = [gesture translationInView:gesture.view];
	_scroll.x += translation.x - _previousTranslation.x;
	_scroll.y += translation.y - _previousTranslation.y;
	_previousTranslation = translation;
	_pending |= Scrolled;
}

- (int)readX:(float *)x y:(float *)y dx:(float *)dx dy:(float *)dy {
	PointerSample sample;
	if (!_clicks.empty()) {
		sample = _clicks.front();
		_clicks.pop_front();
	} else {
		if (!_pending) return 0;
		sample = {_pending, _position, _scroll};
		_scroll = CGPointZero;
		_pending = 0;
	}
	*x = sample.position.x;
	*y = sample.position.y;
	*dx = sample.scroll.x;
	*dy = sample.scroll.y;
	return sample.flags;
}
@end

extern "C" void STS2InstallPadPointer(UIView *view) {
	if (view && view.traitCollection.userInterfaceIdiom == UIUserInterfaceIdiomPad) {
		pointer = [[STS2PadPointer alloc] initWithView:view];
	}
}

extern "C" void STS2ResetPadPointer(void) {
	[pointer reset];
}

extern "C" __attribute__((used, visibility("default"))) int sts2_pointer_read(float *x, float *y, float *dx, float *dy) {
	return [pointer readX:x y:y dx:dx dy:dy];
}
