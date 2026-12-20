export function isNearBottom(element) {
    if (!element) {
        return true;
    }

    return element.scrollHeight
        - element.scrollTop
        - element.clientHeight < 80;
}

export function scrollToBottom(element) {
    if (element) {
        element.scrollTop = element.scrollHeight;
    }
}

export function rememberScroll(element) {
    if (!element) {
        return;
    }

    element.dataset.previousHeight =
        String(element.scrollHeight);

    element.dataset.previousTop =
        String(element.scrollTop);
}

export function restoreScroll(element) {
    if (!element) {
        return;
    }

    const previousHeight =
        Number(element.dataset.previousHeight || 0);

    const previousTop =
        Number(element.dataset.previousTop || 0);

    element.scrollTop =
        previousTop + element.scrollHeight - previousHeight;

    delete element.dataset.previousHeight;
    delete element.dataset.previousTop;
}

export function visibleUnreadIds(element) {
    if (!element ||
        document.visibilityState !== "visible" ||
        !document.hasFocus()) {
        return [];
    }

    // Không đánh dấu đã đọc nếu đang có modal khác
    // che khuất cửa sổ chat.

    const activeModal = document.querySelector("dialog[open]");

    if (activeModal && !activeModal.contains(element)) {
        return [];
    }

    const bounds = element.getBoundingClientRect();

    const top = Math.max(bounds.top, 0);

    const bottom = Math.min(
        bounds.bottom,
        window.innerHeight);

    if (bottom <= top || element.clientHeight === 0) {
        return [];
    }

    return Array.from(
        element.querySelectorAll("[data-unread-id]"))

        .filter(message => {
            const rect = message.getBoundingClientRect();

            if (rect.height <= 0) {
                return false;
            }

            const visibleHeight = Math.max(
                0,
                Math.min(rect.bottom, bottom)
                    - Math.max(rect.top, top));

            return visibleHeight >= Math.min(
                rect.height * 0.6,
                bottom - top);
        })

        .map(message =>
            Number(message.dataset.unreadId))

        .filter(id =>
            Number.isInteger(id) && id > 0)

        .slice(0, 100);
}