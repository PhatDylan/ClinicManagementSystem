export function showPaymentDialog(dialog) {
    if (!dialog) return;

    if (!dialog.dataset.cashierInitialized) {
        dialog.addEventListener("cancel", event => {
            event.preventDefault();
        });

        dialog.dataset.cashierInitialized = "true";
    }

    if (!dialog.open) {
        dialog.showModal();
    }
}

export function closePaymentDialog(dialog) {
    if (dialog && dialog.open) {
        dialog.close();
    }
}


// =====================================================
// CONVERT MONEY TO VIETNAMESE WORDS
// =====================================================

function moneyToVietnameseWords(value) {

    const digits = [
        "không",
        "một",
        "hai",
        "ba",
        "bốn",
        "năm",
        "sáu",
        "bảy",
        "tám",
        "chín"
    ];

    let raw = String(value ?? "0").trim();

    if (!/^\d+$/.test(raw)) {
        return "Không xác định";
    }

    raw = raw.replace(/^0+(?=\d)/, "");

    if (raw === "0") {
        return "Không đồng.";
    }

    function readGroup(number, fullGroup) {

        const hundreds = Math.floor(number / 100);

        const tens = Math.floor((number % 100) / 10);

        const units = number % 10;

        const words = [];

        // Hàng trăm.

        if (hundreds > 0 || fullGroup) {
            words.push(digits[hundreds]);
            words.push("trăm");
        }

        // Hàng chục.

        if (tens > 1) {
            words.push(digits[tens]);
            words.push("mươi");

        } else if (tens === 1) {
            words.push("mười");

        } else if (
            units > 0 &&
            (hundreds > 0 || fullGroup)
        ) {
            words.push("lẻ");
        }

        // Hàng đơn vị.

        if (units === 1 && tens > 1) {
            words.push("mốt");

        } else if (units === 5 && tens > 0) {
            words.push("lăm");

        } else if (units > 0) {
            words.push(digits[units]);
        }

        return words.join(" ");
    }

    function getGroupName(index) {

        const names = [];

        const remainder = index % 3;

        if (remainder === 1) {
            names.push("nghìn");

        } else if (remainder === 2) {
            names.push("triệu");
        }

        const billions = Math.floor(index / 3);

        for (let i = 0; i < billions; i++) {
            names.push("tỷ");
        }

        return names.join(" ");
    }

    const groups = [];

    while (raw.length > 0) {
        groups.push(Number(raw.slice(-3)));
        raw = raw.slice(0, -3);
    }

    const result = [];

    for (let i = groups.length - 1; i >= 0; i--) {

        if (groups[i] === 0) {
            continue;
        }

        const groupText = readGroup(
            groups[i],
            i < groups.length - 1
        );

        const groupName = getGroupName(i);

        result.push(
            [groupText, groupName]
                .filter(Boolean)
                .join(" ")
        );
    }

    const text = result.join(" ").trim();

    return text.charAt(0).toUpperCase()
        + text.slice(1)
        + " đồng chẵn.";
}


// =====================================================
// FORMAT SIGNATURE AND FOOTER
// =====================================================

function formatPrintSignature(receipt, doc) {

    const signature = receipt.querySelector(
        ".print-signature"
    );

    const footer = receipt.querySelector(
        ".print-footer"
    );

    // Lấy tên thu ngân từ mẫu in hiện tại.

    const oldCashier = footer?.querySelector(
        ".print-cashier-name"
    );

    const cashierColumn = signature?.querySelector(
        ".print-signature-column:last-child"
    );

    const existingCashier = cashierColumn?.querySelector(
        ".print-cashier-name"
    );

    let cashierName = (
        oldCashier?.textContent?.trim() ||
        existingCashier?.textContent?.trim() ||
        ""
    );

    // Bỏ tiền tố "Người in hóa đơn:".

    cashierName = cashierName
        .replace(/^Người in hóa đơn\s*:\s*/i, "")
        .trim();

    // Xóa dòng Người in hóa đơn cũ.

    oldCashier?.remove();

    // Chuyển tên tài khoản xuống dưới chữ ký thu ngân.

    if (cashierColumn && cashierName) {

        existingCashier?.remove();

        const cashier = doc.createElement("strong");

        cashier.className = "print-cashier-name";

        cashier.textContent = cashierName;

        cashierColumn.appendChild(cashier);
    }

    // Chỉ giữ lại hai dòng cảm ơn cuối hóa đơn.

    if (footer) {

        footer.replaceChildren();

        const thankYou = doc.createElement("p");

        thankYou.textContent =
            "Cảm ơn quý khách đã tin tưởng Phòng khám Đa khoa An Nhiên.";

        const keepInvoice = doc.createElement("p");

        keepInvoice.textContent =
            "Vui lòng giữ lại hóa đơn để đối chiếu khi cần thiết.";

        footer.appendChild(thankYou);

        footer.appendChild(keepInvoice);
    }

    // Giữ chữ ký và lời cảm ơn cùng nhau khi in.

    if (
        signature &&
        footer &&
        signature.parentNode === footer.parentNode &&
        signature.nextElementSibling === footer
    ) {

        const printEnd = doc.createElement("section");

        printEnd.className = "print-end";

        signature.parentNode.insertBefore(
            printEnd,
            signature
        );

        printEnd.appendChild(signature);

        printEnd.appendChild(footer);
    }
}


// =====================================================
// PRINT PAYMENT RECEIPT
// =====================================================

export function printPaymentReceipt(elementId) {

    const source = document.getElementById(elementId);

    if (!source) {

        throw new Error(
            "Không tìm thấy nội dung hóa đơn."
        );
    }

    // ==================== CREATE IFRAME ====================

    const frame = document.createElement("iframe");

    frame.style.position = "fixed";

    frame.style.right = "0";

    frame.style.bottom = "0";

    frame.style.width = "210mm";

    frame.style.height = "297mm";

    frame.style.border = "0";

    frame.style.opacity = "0";

    frame.style.pointerEvents = "none";

    frame.setAttribute("aria-hidden", "true");

    document.body.appendChild(frame);

    const win = frame.contentWindow;

    const doc = frame.contentDocument;

    if (!win || !doc) {

        frame.remove();

        throw new Error(
            "Không thể mở bản in."
        );
    }

    // ==================== HTML DOCUMENT ====================

    doc.open();

    doc.write(`<!DOCTYPE html>
<html lang="vi">
<head>
    <meta charset="utf-8">
    <title>Hóa đơn thanh toán - An Nhiên</title>
</head>
<body></body>
</html>`);

    doc.close();

    const style = doc.createElement("style");

    style.textContent = `

/* =====================================================
   AN NHIEN - PROFESSIONAL A4 PRINT INVOICE
   ===================================================== */

:root {
    --print-blue: #174e78;
    --print-text: #202830;
    --print-muted: #626b74;
    --print-border: #cfd7df;
    --print-light: #f5f7fa;
    --print-green: #23785f;
}


/* =====================================================
   RESET / A4
   ===================================================== */

* {
    box-sizing: border-box;
}

@page {
    size: A4 portrait;
    margin: 10mm 12mm;
}

html,
body {
    width: 100%;
    height: auto;

    margin: 0;
    padding: 0;

    background: #ffffff;
    color: var(--print-text);

    font-family: Arial, Helvetica, sans-serif;

    font-size: 10pt;
    line-height: 1.4;

    -webkit-print-color-adjust: exact;
    print-color-adjust: exact;
}

p,
h1,
h2,
h3 {
    margin: 0;
}


/* =====================================================
   RECEIPT
   ===================================================== */

.print-receipt {
    display: block !important;

    width: 100% !important;
    max-width: none !important;

    height: auto !important;
    min-height: 0 !important;
    max-height: none !important;

    overflow: visible !important;

    margin: 0 !important;

    padding: 5mm 0 0 !important;

    border: none;

    border-top: 2mm solid var(--print-blue);

    background: #ffffff;

    box-shadow: none !important;
}


/* =====================================================
   HEADER
   ===================================================== */

.print-brand {
    text-align: center;

    margin-bottom: 5mm;

    break-inside: avoid;

    page-break-inside: avoid;
}

.print-brand h2 {
    color: var(--print-blue);

    font-size: 16pt;

    font-weight: 700;

    letter-spacing: .15px;

    line-height: 1.35;

    margin-bottom: 1.5mm;
}

.print-brand-subtitle {
    font-size: 9pt;

    color: var(--print-muted);

    line-height: 1.5;
}

.print-brand-divider {
    width: 30mm;

    height: 1.5px;

    background: var(--print-blue);

    margin: 3mm auto;
}

.print-brand h1 {
    color: var(--print-blue);

    font-size: 20pt;

    font-weight: 700;

    letter-spacing: .4px;

    line-height: 1.35;

    margin-bottom: 1mm;
}

.print-invoice-code {
    color: #414e5a;

    font-size: 9.5pt;
}

.print-invoice-code strong {
    font-weight: 600;
}


/* =====================================================
   PATIENT INFORMATION
   ===================================================== */

.print-info {
    display: grid;

    grid-template-columns:
        minmax(0, 1fr)
        minmax(0, 1fr);

    gap: 4mm;

    background: var(--print-light);

    border: 1px solid var(--print-border);

    border-radius: 5px;

    padding: 3mm 4mm;

    margin-bottom: 4mm;

    break-inside: avoid;

    page-break-inside: avoid;
}

.print-info-column {
    min-width: 0;

    display: flex;

    flex-direction: column;

    gap: 1.5mm;
}

.print-info-column p {
    display: flex;

    flex-wrap: wrap;

    align-items: baseline;

    gap: 1.5mm;

    font-size: 9.5pt;

    line-height: 1.4;

    overflow-wrap: anywhere;
}

.print-info-column p > span {
    color: #414e5a;

    flex-shrink: 0;
}

.print-info-column strong {
    color: #182631;

    font-weight: 600;
}


/* =====================================================
   COMMON TABLE
   ===================================================== */

table {
    width: 100%;

    border-collapse: collapse;

    table-layout: fixed;

    margin: 0;

    font-size: 9pt;
}

thead {
    display: table-header-group;
}

table th {
    background: #eaf0f5;

    color: #203f55;

    font-weight: 700;

    border: 1px solid var(--print-border);

    padding: 2mm;

    line-height: 1.4;

    text-align: left;

    vertical-align: middle;
}

table td {
    border: 1px solid var(--print-border);

    padding: 2mm;

    line-height: 1.4;

    color: var(--print-text);

    background: #ffffff;

    vertical-align: middle;

    overflow-wrap: anywhere;
}

table tr {
    break-inside: avoid;

    page-break-inside: avoid;
}

table tbody tr:nth-child(even) td {
    background: #fafbfd;
}


/* =====================================================
   INVOICE ITEMS TABLE
   ===================================================== */

.print-items-table th:nth-child(1),
.print-items-table td:nth-child(1),
.print-items-table th:nth-child(3),
.print-items-table td:nth-child(3) {
    text-align: center;
}

.print-items-table th:nth-child(4),
.print-items-table td:nth-child(4),
.print-items-table th:nth-child(5),
.print-items-table td:nth-child(5) {
    text-align: right;

    font-variant-numeric: tabular-nums;
}

.print-items-table td:nth-child(2) {
    font-weight: 500;
}

.print-items-table td:last-child {
    font-weight: 600;
}

.print-items-table td.print-empty {
    text-align: center;

    color: var(--print-muted);

    padding: 4mm;
}


/* =====================================================
   INVOICE TOTAL
   ===================================================== */

.print-summary {
    margin: 3mm 0 4mm;

    break-inside: avoid;

    page-break-inside: avoid;
}

.print-grand-total {
    display: flex;

    align-items: baseline;

    justify-content: flex-end;

    gap: 7mm;

    margin-bottom: 1mm;

    color: var(--print-blue);
}

.print-grand-total > span {
    font-size: 11pt;

    font-weight: 700;
}

.print-grand-total > strong {
    font-size: 14pt;

    font-weight: 700;

    font-variant-numeric: tabular-nums;
}

.print-amount-words {
    text-align: right;

    font-size: 8.5pt;

    font-style: italic;

    color: var(--print-muted);

    margin: 1mm 0 2mm;

    line-height: 1.5;

    overflow-wrap: anywhere;
}

.print-total-details {
    width: 83mm;

    max-width: 100%;

    margin-left: auto;

    padding-top: 2mm;

    border-top: 1px solid #d7dfe6;
}

.print-total-row {
    display: flex;

    justify-content: space-between;

    align-items: baseline;

    gap: 5mm;

    padding: 1mm 0;

    font-size: 9.5pt;
}

.print-total-row > span {
    color: #414a52;
}

.print-total-row > strong {
    color: #202830;

    font-weight: 700;

    text-align: right;

    font-variant-numeric: tabular-nums;

    overflow-wrap: anywhere;
}


/* =====================================================
   PAYMENT STATUS
   ===================================================== */

.print-total-row .print-status-paid {
    color: var(--print-green);
}

.print-total-row .print-status-unpaid {
    color: #ad7a20;
}

.print-total-row .print-status-partial,
.print-total-row .print-status-partiallypaid {
    color: var(--print-blue);
}

.print-total-row .print-status-cancelled {
    color: #b84048;
}


/* =====================================================
   PAYMENT HISTORY
   ===================================================== */

.print-transactions {
    margin-top: 4mm;

    margin-bottom: 3mm;
}

.print-transactions h3 {
    color: var(--print-blue);

    font-size: 11pt;

    font-weight: 700;

    margin-bottom: 2mm;

    break-after: avoid;

    page-break-after: avoid;
}

.print-payment-table {
    font-size: 8.8pt;
}

.print-payment-table th,
.print-payment-table td {
    text-align: center;

    padding: 2mm 1.5mm;
}

.print-payment-table td:nth-child(3),
.print-payment-table td:nth-child(4),
.print-payment-table td:nth-child(5) {
    text-align: right;

    font-variant-numeric: tabular-nums;
}

.print-payment-table td:last-child {
    font-size: 8.5pt;
}

.print-history-note {
    margin: 2mm 0;

    font-size: 8.5pt;

    color: #626b74;

    font-style: italic;
}


/* =====================================================
   FOLLOW-UP INFORMATION
   ===================================================== */

.print-followup {
    margin: 3mm 0;

    padding: 2.5mm 3mm;

    border: 1px solid #cbdce9;

    border-left: 3px solid var(--print-blue);

    border-radius: 4px;

    background: #f3f7fb;

    break-inside: avoid;

    page-break-inside: avoid;
}

.print-followup h3 {
    font-size: 10.5pt;

    font-weight: 700;

    color: var(--print-blue);

    margin-bottom: 1.5mm;
}

.print-followup p {
    font-size: 9pt;

    line-height: 1.4;

    margin: 0.5mm 0;

    overflow-wrap: anywhere;
}

.print-followup strong {
    color: #253c50;
}


/* =====================================================
   SIGNATURE AND FOOTER GROUP
   ===================================================== */

.print-end {
    display: block;

    width: 100%;

    height: auto;

    min-height: 0;

    margin: 0;

    padding: 0;

    break-inside: avoid;

    page-break-inside: avoid;
}


/* =====================================================
   SIGNATURE
   ===================================================== */

.print-signature {
    display: grid;

    grid-template-columns:
        minmax(0, 1fr)
        minmax(0, 1fr);

    gap: 12mm;

    margin-top: 5mm;

    margin-bottom: 0;

    text-align: center;

    break-inside: avoid;

    page-break-inside: avoid;
}

.print-signature-column {
    min-width: 0;

    min-height: 0;

    margin: 0;

    padding: 0;
}

.print-signature-column > strong {
    display: block;

    font-size: 10.5pt;

    font-weight: 700;

    color: #202830;

    margin-bottom: 1mm;
}

.print-signature-column > span {
    display: block;

    font-size: 8.5pt;

    font-style: italic;

    color: #626b74;
}


/* ==================== SIGNATURE SPACE ==================== */

.print-signature-space {
    height: 16mm;

    min-height: 0;

    margin: 0;

    padding: 0;
}


/* ==================== CASHIER NAME ==================== */

.print-signature-column > .print-cashier-name {
    display: block;

    margin: 0;

    padding: 0;

    font-size: 10pt;

    font-weight: 700;

    font-style: normal;

    color: #202830;

    text-align: center;

    overflow-wrap: anywhere;
}


/* =====================================================
   FOOTER
   ===================================================== */

.print-footer {
    display: block;

    width: 100%;

    height: auto;

    min-height: 0;

    margin: 4mm 0 0;

    padding: 0;

    border: none;

    background: transparent;

    text-align: center;

    font-size: 8pt;

    font-style: italic;

    color: #69737d;

    line-height: 1.5;

    break-inside: avoid;

    page-break-inside: avoid;
}

.print-footer p {
    margin: 0.5mm 0;

    padding: 0;
}

.print-footer-divider {
    display: none !important;
}

.print-footer .print-cashier-name {
    display: none !important;
}


/* =====================================================
   PRINT SETTINGS
   ===================================================== */

@media print {

    html,
    body {
        width: 100% !important;

        height: auto !important;

        min-height: 0 !important;

        max-height: none !important;

        margin: 0 !important;

        padding: 0 !important;

        overflow: visible !important;

        background: #ffffff;
    }

    .print-receipt {
        width: 100% !important;

        max-width: none !important;

        height: auto !important;

        min-height: 0 !important;

        overflow: visible !important;

        break-after: auto;

        page-break-after: auto;
    }

    button,
    .no-print {
        display: none !important;
    }

    .print-info,
    .print-summary,
    .print-followup,
    .print-signature,
    .print-footer,
    .print-end {
        break-inside: avoid;

        page-break-inside: avoid;
    }
}

    `;

    doc.head.appendChild(style);


    // =====================================================
    // COPY RECEIPT CONTENT
    // =====================================================

    const receipt = doc.importNode(source, true);

    receipt.removeAttribute("hidden");

    receipt.removeAttribute("id");

    receipt.style.display = "block";

    receipt.classList.add("print-receipt");


    // =====================================================
    // CONVERT TOTAL AMOUNT TO WORDS
    // =====================================================

    const amountElements = receipt.querySelectorAll(
        "[data-print-amount]"
    );

    amountElements.forEach(element => {

        const amount =
            element.getAttribute("data-print-amount");

        element.textContent =
            moneyToVietnameseWords(amount);
    });


    // =====================================================
    // FORMAT SIGNATURE AND FOOTER
    // =====================================================

    formatPrintSignature(receipt, doc);


    // =====================================================
    // RENDER PRINT DOCUMENT
    // =====================================================

    doc.body.appendChild(receipt);

    win.addEventListener(
        "afterprint",
        () => frame.remove(),
        { once: true }
    );

    try {

        win.focus();

        win.print();

    } catch (error) {

        frame.remove();

        throw error;
    }

    // Dọn iframe nếu trình duyệt không phát afterprint.

    setTimeout(
        () => frame.remove(),
        120000
    );
}