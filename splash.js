// Builds the app icon as stacked layers and folds its box open and shut while the app loads. Only transform and
// opacity are animated, which browsers run off the main thread, so the box keeps moving while .NET starts up.
(() => {
    const VIEW_BOX = 135.47;
    const ICON_SCALE = 1.0792;
    const ICON_OFFSET = [-5.3622, -8.1382];
    const BOX_OFFSET_Y = 5.8208;
    const OUTLINE_WIDTH = 5.54;
    const CURSOR_OUTLINE_WIDTH = 10.583;
    const OUTLINE = '#000';
    const FILL = '#fff';
    const INTERIOR = '#989898';
    const CURSOR_PATH = 'm71.333 65.388-9.5257-20.497-10.905 15.241v-47.3l36.789 28.906h-18.657l9.46 20.3z';
    const PLUS_PATH = 'm87.954 32.886h-13.282v-4.4272h13.282v-13.282h4.4272v13.282h13.282v4.4272h-13.282v13.282h-4.4272z';
    const PLUS_CENTRE = [90.17, 24.85];

    const LEFT = [22.24, 47];
    const FRONT = [67.74, 63.86];
    const RIGHT = [113.23, 47];
    const BACK = [67.85, 34.74];
    const LEFT_BOTTOM = [22.41, 102.54];
    const BOTTOM = [67.85, 124.48];
    const RIGHT_BOTTOM = [113.29, 102.54];

    const FLAP_DEPTH = 0.5;
    const UPRIGHT_HEIGHT = 44;
    const UPRIGHT_ANGLE = 90;
    const HANGING_ANGLE = 270;
    const CURSOR_HIDDEN_DEPTH = 58;

    const LOOP_MS = 3400;
    const FRAME_MS = 20;
    const FLAP_TURN_MS = 380;
    const SPLASH_FADE_MS = 200;
    const CURSOR_RISE = [640, 1000];
    const CURSOR_SINK = [2150, 2450];
    const PLUS_SHOW = [940, 1160];
    const PLUS_HIDE = [2000, 2140];
    const OVERSHOOT = 1.70158;

    const FLAPS = {
        frontLeft: { hinge: [LEFT, FRONT], opposite: [BACK, RIGHT], tips: [[11.35, 67.52], [56.46, 88.85]], opensAt: 250, closesAt: 2550 },
        frontRight: { hinge: [FRONT, RIGHT], opposite: [LEFT, BACK], tips: [[79.01, 88.85], [124.12, 67.52]], opensAt: 350, closesAt: 2450 },
        backLeft: { hinge: [LEFT, BACK], opposite: [FRONT, RIGHT], opensAt: 350, closesAt: 2450 },
        backRight: { hinge: [BACK, RIGHT], opposite: [LEFT, FRONT], opensAt: 150, closesAt: 2650 },
    };

    const add = (a, b) => [a[0] + b[0], a[1] + b[1]];
    const subtract = (a, b) => [a[0] - b[0], a[1] - b[1]];
    const scale = (a, factor) => [a[0] * factor, a[1] * factor];
    const middle = (a, b) => scale(add(a, b), 0.5);
    const cross = (a, b) => a[0] * b[1] - a[1] * b[0];
    const dot = (a, b) => a[0] * b[0] + a[1] * b[1];
    const toDegrees = radians => (radians * 180 / Math.PI + 360) % 360;
    const toRadians = degrees => degrees * Math.PI / 180;
    const format = value => +value.toFixed(5);

    const depthOf = flap => middle(subtract(flap.opposite[0], flap.hinge[0]), subtract(flap.opposite[1], flap.hinge[1]));
    const closedOutline = flap => [flap.hinge[0], flap.hinge[1], middle(flap.hinge[1], flap.opposite[1]), middle(flap.hinge[0], flap.opposite[0])];
    const openOutline = flap => [flap.hinge[0], flap.hinge[1], flap.tips[1], flap.tips[0]];

    const openAngleOf = flap => {
        const depth = depthOf(flap);
        const tipDepth = middle(subtract(flap.tips[0], flap.hinge[0]), subtract(flap.tips[1], flap.hinge[1]));
        const cosine = tipDepth[0] / (FLAP_DEPTH * depth[0]);
        const sine = (depth[1] * cosine - tipDepth[1] / FLAP_DEPTH) / UPRIGHT_HEIGHT;
        return toDegrees(Math.atan2(sine, cosine));
    };

    const edgeOnAngleOf = flap => {
        const hinge = subtract(flap.hinge[1], flap.hinge[0]);
        return toDegrees(Math.atan2(-cross(hinge, depthOf(flap)), cross(hinge, [0, -UPRIGHT_HEIGHT])));
    };

    const easeInOut = t => t < 0.5 ? 4 * t ** 3 : 1 - (2 - 2 * t) ** 3 / 2;
    const easeOutBack = t => 1 + (OVERSHOOT + 1) * (t - 1) ** 3 + OVERSHOOT * (t - 1) ** 2;
    const easeInBack = t => (OVERSHOOT + 1) * t ** 3 - OVERSHOOT * t ** 2;
    const easeIn = t => t ** 3;

    const tween = (time, [start, end], from, to, easing) =>
        time <= start ? from : time >= end ? to : from + (to - from) * easing((time - start) / (end - start));

    const flapAngle = (flap, openAngle, time) => time < flap.closesAt
        ? tween(time, [flap.opensAt, flap.opensAt + FLAP_TURN_MS], 0, openAngle, easeInOut)
        : tween(time, [flap.closesAt, flap.closesAt + FLAP_TURN_MS], openAngle, 0, easeInOut);

    const cursorDepth = time => time < CURSOR_SINK[0]
        ? tween(time, CURSOR_RISE, CURSOR_HIDDEN_DEPTH, 0, easeOutBack)
        : tween(time, CURSOR_SINK, 0, CURSOR_HIDDEN_DEPTH, easeIn);

    const plusScale = time => time < PLUS_HIDE[0]
        ? tween(time, PLUS_SHOW, 0, 1, easeOutBack)
        : tween(time, PLUS_HIDE, 1, 0, easeInBack);

    const points = outline => outline.map(point => point.join(',')).join(' ');
    const svg = content =>
        `<svg viewBox="0 0 ${VIEW_BOX} ${VIEW_BOX}"><g transform="matrix(${ICON_SCALE} 0 0 ${ICON_SCALE} ${ICON_OFFSET.join(' ')})">${content}</g></svg>`;
    const outlined = content =>
        svg(`<g transform="translate(0 ${BOX_OFFSET_Y})" stroke="${OUTLINE}" stroke-width="${OUTLINE_WIDTH}" stroke-linejoin="round" stroke-linecap="round">${content}</g>`);
    const polygon = outline => `<polygon points="${points(outline)}" fill="${FILL}"/>`;
    const filledPath = path =>
        svg(`<path d="${path}" fill="${FILL}" stroke="${OUTLINE}" stroke-width="${CURSOR_OUTLINE_WIDTH}" stroke-linejoin="round" paint-order="stroke"/>`);

    const icon = document.querySelector('.splash-icon');
    if (!icon)
        return;

    const pixelsPerUnit = icon.clientWidth / VIEW_BOX;
    const toScreenVector = vector => scale(vector, ICON_SCALE * pixelsPerUnit);
    const toScreen = ([x, y]) => add(toScreenVector([x, y + BOX_OFFSET_Y]), scale(ICON_OFFSET, pixelsPerUnit));

    // Seen along its hinge, a turning flap is its drawing stretched across the hinge and sheared along it. Written with
    // primitive functions only, browsers interpolate it number by number; Firefox decomposes matrix3d() unstably here.
    const turnTransform = (flap, restAngle) => {
        const origin = toScreen(flap.hinge[0]);
        const hinge = toScreenVector(subtract(flap.hinge[1], flap.hinge[0]));
        const along = scale(hinge, 1 / Math.hypot(...hinge));
        const across = [-along[1], along[0]];
        const depth = toScreenVector(depthOf(flap));
        const up = toScreenVector([0, -UPRIGHT_HEIGHT]);
        const depthAt = angle => add(scale(depth, Math.cos(toRadians(angle))), scale(up, Math.sin(toRadians(angle))));
        const rest = depthAt(restAngle);
        const hingeAngle = Math.atan2(hinge[1], hinge[0]);
        const intoHinge = `translate(${format(origin[0])}px, ${format(origin[1])}px) rotate(${format(hingeAngle)}rad)`;
        const outOfHinge = `rotate(${format(-hingeAngle)}rad) translate(${format(-origin[0])}px, ${format(-origin[1])}px)`;
        return angle => {
            const current = depthAt(angle);
            const stretch = dot(current, across) / dot(rest, across);
            const shear = (dot(current, along) - dot(rest, along)) / dot(rest, across);
            return `${intoHinge} scale(1, ${format(stretch)}) skewX(${format(Math.atan(shear))}rad) ${outOfHinge}`;
        };
    };

    const addLayer = (markup, opacity = 1) => {
        const layer = document.createElement('div');
        layer.className = 'splash-layer';
        layer.innerHTML = markup;
        layer.style.opacity = String(opacity);
        icon.append(layer);
        return layer;
    };

    const keyframes = frameAt => Array.from({ length: LOOP_MS / FRAME_MS + 1 }, (_, index) => {
        const time = index * FRAME_MS;
        return { offset: time / LOOP_MS, ...frameAt(time) };
    });

    const animate = (layer, frameAt) => layer.animate(keyframes(frameAt), { duration: LOOP_MS, iterations: Infinity });

    const animateFrontFlap = (flap, closedLayer, openLayer) => {
        const openAngle = openAngleOf(flap);
        const edgeOnAngle = edgeOnAngleOf(flap);
        const turnClosed = turnTransform(flap, 0);
        const turnOpen = turnTransform(flap, openAngle);
        return [
            animate(closedLayer, time => {
                const angle = flapAngle(flap, openAngle, time);
                return { transform: turnClosed(angle), opacity: angle < edgeOnAngle ? 1 : 0 };
            }),
            animate(openLayer, time => {
                const angle = flapAngle(flap, openAngle, time);
                return { transform: turnOpen(angle), opacity: angle < edgeOnAngle ? 0 : 1 };
            }),
        ];
    };

    const animateBackFlap = (flap, behindLayer, inFrontLayer) => {
        const turn = turnTransform(flap, 0);
        return [
            animate(behindLayer, time => {
                const angle = flapAngle(flap, HANGING_ANGLE, time);
                return { transform: turn(angle), opacity: angle < UPRIGHT_ANGLE ? 0 : 1 };
            }),
            animate(inFrontLayer, time => {
                const angle = flapAngle(flap, HANGING_ANGLE, time);
                return { transform: turn(angle), opacity: angle < UPRIGHT_ANGLE ? 1 : 0 };
            }),
        ];
    };

    const stopWhenSplashCloses = (splash, animations) => new MutationObserver((_, observer) => {
        if (!splash.classList.contains('splash-close'))
            return;
        observer.disconnect();
        setTimeout(() => animations.forEach(animation => animation.cancel()), SPLASH_FADE_MS);
    }).observe(splash, { attributes: true, attributeFilter: ['class'] });

    const backLeftBehind = addLayer(outlined(polygon(closedOutline(FLAPS.backLeft))), 0);
    const backRightBehind = addLayer(outlined(polygon(closedOutline(FLAPS.backRight))), 0);
    addLayer(outlined(`<polygon points="${points([LEFT, FRONT, RIGHT, BACK])}" fill="${INTERIOR}" stroke="none"/><polyline points="${points([LEFT, BACK, RIGHT])}" fill="none"/>`));
    const cursor = addLayer(filledPath(CURSOR_PATH));
    const plus = addLayer(filledPath(PLUS_PATH));
    addLayer(outlined(polygon([LEFT, FRONT, BOTTOM, LEFT_BOTTOM]) + polygon([FRONT, RIGHT, RIGHT_BOTTOM, BOTTOM])));
    const backLeftInFront = addLayer(outlined(polygon(closedOutline(FLAPS.backLeft))), 0);
    const frontRightClosed = addLayer(outlined(polygon(closedOutline(FLAPS.frontRight))), 0);
    const frontRightOpen = addLayer(outlined(polygon(openOutline(FLAPS.frontRight))));
    const frontLeftClosed = addLayer(outlined(polygon(closedOutline(FLAPS.frontLeft))), 0);
    const frontLeftOpen = addLayer(outlined(polygon(openOutline(FLAPS.frontLeft))));
    const backRightInFront = addLayer(outlined(polygon(closedOutline(FLAPS.backRight))), 0);

    const plusCentre = toScreen(PLUS_CENTRE);
    plus.style.transformOrigin = `${plusCentre[0]}px ${plusCentre[1]}px`;

    if (matchMedia('(prefers-reduced-motion: reduce)').matches)
        return;

    stopWhenSplashCloses(icon.closest('.avalonia-splash'), [
        ...animateFrontFlap(FLAPS.frontLeft, frontLeftClosed, frontLeftOpen),
        ...animateFrontFlap(FLAPS.frontRight, frontRightClosed, frontRightOpen),
        ...animateBackFlap(FLAPS.backLeft, backLeftBehind, backLeftInFront),
        ...animateBackFlap(FLAPS.backRight, backRightBehind, backRightInFront),
        animate(cursor, time => ({ transform: `translateY(${(cursorDepth(time) * ICON_SCALE * pixelsPerUnit).toFixed(2)}px)` })),
        animate(plus, time => ({ transform: `scale(${plusScale(time).toFixed(3)})` })),
    ]);
})();
