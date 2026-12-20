export function createSlider(root) {

    if (!root) {
        throw new Error("Không tìm thấy Doctor Slider.");
    }

    const track = root.querySelector("[data-doctor-track]");

    const prevButton = root.querySelector("[data-doctor-prev]");

    const nextButton = root.querySelector("[data-doctor-next]");

    if (!track || !prevButton || !nextButton) {
        throw new Error("Doctor Slider chưa đầy đủ thành phần.");
    }

    let disposed = false;

    let animationFrame = 0;

    const tolerance = 2;

    // =====================================================
    // MAX SCROLL
    // =====================================================

    function getMaxScroll() {

        return Math.max(
            0,
            track.scrollWidth - track.clientWidth
        );
    }

    // =====================================================
    // UPDATE BUTTONS
    // =====================================================

    function updateButtons() {

        if (disposed) {
            return;
        }

        const maxScroll = getMaxScroll();

        const currentScroll = track.scrollLeft;

        const hasOverflow = maxScroll > tolerance;

        // Nếu đang ở card đầu tiên thì khóa nút trái.

        prevButton.disabled =
            !hasOverflow ||
            currentScroll <= tolerance;

        // Nếu đã đến card cuối cùng thì khóa nút phải.

        nextButton.disabled =
            !hasOverflow ||
            currentScroll >= maxScroll - tolerance;
    }

    // =====================================================
    // SCHEDULE UPDATE
    // =====================================================

    function scheduleUpdate() {

        if (disposed) {
            return;
        }

        if (animationFrame) {

            cancelAnimationFrame(animationFrame);
        }

        animationFrame = requestAnimationFrame(() => {

            animationFrame = 0;

            updateButtons();
        });
    }

    // =====================================================
    // GET CARD WIDTH + GAP
    // =====================================================

    function getScrollStep() {

        const firstCard =
            track.querySelector(".doctor-team-card");

        if (!firstCard) {
            return 0;
        }

        const cardWidth =
            firstCard.getBoundingClientRect().width;

        const style =
            window.getComputedStyle(track);

        const gap =
            parseFloat(style.columnGap) || 0;

        return cardWidth + gap;
    }

    // =====================================================
    // MOVE SLIDER
    // =====================================================

    function move(direction) {

        if (disposed) {
            return;
        }

        const step = getScrollStep();

        const maxScroll = getMaxScroll();

        if (step <= 0 || maxScroll <= tolerance) {

            updateButtons();

            return;
        }

        const currentIndex =
            Math.round(track.scrollLeft / step);

        const targetIndex =
            currentIndex + direction;

        const targetScroll = Math.max(
            0,
            Math.min(
                targetIndex * step,
                maxScroll
            )
        );

        const reduceMotion = window.matchMedia(
            "(prefers-reduced-motion: reduce)"
        ).matches;

        track.scrollTo({

            left: targetScroll,

            behavior: reduceMotion
                ? "auto"
                : "smooth"
        });

        scheduleUpdate();
    }

    // =====================================================
    // PREVIOUS / NEXT
    // =====================================================

    function onPrevious() {

        move(-1);
    }

    function onNext() {

        move(1);
    }

    // =====================================================
    // KEYBOARD SUPPORT
    // =====================================================

    function onKeyDown(event) {

        if (event.target !== track) {
            return;
        }

        if (event.key === "ArrowLeft") {

            event.preventDefault();

            move(-1);
        }
        else if (event.key === "ArrowRight") {

            event.preventDefault();

            move(1);
        }
    }

    // =====================================================
    // REGISTER EVENTS
    // =====================================================

    prevButton.addEventListener(
        "click",
        onPrevious
    );

    nextButton.addEventListener(
        "click",
        onNext
    );

    track.addEventListener(
        "scroll",
        scheduleUpdate,
        { passive: true }
    );

    track.addEventListener(
        "keydown",
        onKeyDown
    );

    window.addEventListener(
        "resize",
        scheduleUpdate
    );

    // =====================================================
    // OBSERVE SIZE CHANGES
    // =====================================================

    let resizeObserver = null;

    if (typeof ResizeObserver !== "undefined") {

        resizeObserver = new ResizeObserver(() => {

            scheduleUpdate();
        });

        resizeObserver.observe(root);

        resizeObserver.observe(track);
    }

    // =====================================================
    // REFRESH AFTER FILTER
    // =====================================================

    function refresh(resetPosition = false) {

        if (disposed) {
            return;
        }

        if (resetPosition) {

            track.scrollTo({

                left: 0,

                behavior: "auto"
            });
        }

        updateButtons();

        scheduleUpdate();
    }

    // =====================================================
    // DISPOSE
    // =====================================================

    function dispose() {

        if (disposed) {
            return;
        }

        disposed = true;

        prevButton.removeEventListener(
            "click",
            onPrevious
        );

        nextButton.removeEventListener(
            "click",
            onNext
        );

        track.removeEventListener(
            "scroll",
            scheduleUpdate
        );

        track.removeEventListener(
            "keydown",
            onKeyDown
        );

        window.removeEventListener(
            "resize",
            scheduleUpdate
        );

        if (resizeObserver) {

            resizeObserver.disconnect();

            resizeObserver = null;
        }

        if (animationFrame) {

            cancelAnimationFrame(animationFrame);

            animationFrame = 0;
        }
    }

    // ==================== INITIAL UPDATE ====================

    refresh(true);

    // Các phương thức để Blazor gọi thông qua
    // IJSObjectReference.

    return {

        refresh,

        dispose
    };
}