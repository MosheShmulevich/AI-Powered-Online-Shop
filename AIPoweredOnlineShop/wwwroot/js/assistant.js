(() => {
    const log = document.getElementById("conversation");
    const form = document.getElementById("ask-form");
    const input = document.getElementById("question");
    const clear = document.getElementById("clear-chat");
    const send = form.querySelector("button");
    const money = new Intl.NumberFormat("en-IL", { style: "currency", currency: "ILS" });
    let previousIds = [];
    let history = [];

    function add(parent, tag, text, classes = "") {
        const node = document.createElement(tag);
        node.className = classes;
        node.textContent = text;
        parent.append(node);
        return node;
    }

    function price(parent, item) {
        if (item.originalPrice != null)
            add(parent, "del", money.format(item.originalPrice), "text-muted me-2");
        add(parent, "strong", money.format(item.price), "text-success");
    }

    function link(parent, item) {
        const action = add(parent, "a", "View product", "btn btn-primary product-link");
        action.href = log.dataset.details + "/" + encodeURIComponent(item.id);
        action.setAttribute("aria-label", "View product: " + item.name);
    }

    function cards(products) {
        const grid = add(log, "div", "", "matches");
        for (const item of products) {
            const card = add(grid, "article", "", "card p-3");
            if (item.imageUrl) {
                const url = new URL(item.imageUrl.replace(/^~\//, log.dataset.root), location.href);
                if (url.origin === location.origin) {
                    const image = add(card, "img", "");
                    image.alt = "";
                    image.src = url.href;
                }
            }
            add(card, "h2", item.name, "h6 mt-2");
            add(card, "p", item.reason, "match-reason");
            add(card, "p", item.specifications || "Not specified", "small");
            price(add(card, "p", ""), item);
            add(card, "p", item.stockQuantity + " in stock", "small");
            link(card, item);
        }
    }

    function compare(products) {
        const table = add(add(log, "div", "", "table-responsive"), "table", "", "table table-striped");
        add(table, "caption", "Product comparison", "visually-hidden");
        const head = add(add(table, "thead", ""), "tr", "");
        add(head, "th", "Product").scope = "col";
        for (const item of products) add(head, "th", item.name).scope = "col";
        const body = add(table, "tbody", "");
        function row(label, render) {
            const tr = add(body, "tr", "");
            add(tr, "th", label).scope = "row";
            for (const item of products) render(add(tr, "td", ""), item);
        }
        row("Price", price);
        row("In stock", (cell, item) => cell.textContent = item.stockQuantity);
        row("Category", (cell, item) => cell.textContent = item.category);
        const fields = new Set(products.flatMap(item => Object.keys(item.attributes)));
        for (const field of fields) {
            row(field, (cell, item) => cell.textContent = item.attributes[field] || "Not specified");
        }
        row("Specifications", (cell, item) => cell.textContent = item.specifications || "Not specified");
        row("Details", link);
    }

    clear.onclick = () => {
        previousIds = [];
        history = [];
        log.replaceChildren();
        input.value = "";
        input.focus();
    };
    document.querySelectorAll("#suggestions button").forEach(button => {
        button.addEventListener("click", () => {
            if (send.disabled) return;
            if (button.id === "compare-phones") {
                sendQuestion(button.textContent.trim(), button.id);
                return;
            }
            input.value = button.textContent.trim();
            input.focus();
        });
    });

    form.addEventListener("submit", event => {
        event.preventDefault();
        sendQuestion(input.value.trim());
    });

    async function sendQuestion(question, quickAction) {
        if (!question || send.disabled) return;
        send.disabled = clear.disabled = true;
        input.value = "";
        add(log, "p", question, "bubble mine");
        const reply = add(log, "p", "Checking the catalog…", "bubble");
        log.scrollTop = log.scrollHeight;
        try {
            const response = await fetch(form.action, {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                    RequestVerificationToken: form.elements.__RequestVerificationToken.value
                },
                body: JSON.stringify(quickAction ? { question, quickAction } : { question, previousIds, history }),
                signal: AbortSignal.timeout(25000)
            });
            if (response.status === 429) {
                reply.textContent = "Too many questions. Please wait a minute and try again.";
                return;
            }
            const result = await response.json();
            reply.textContent = result.message || "Please refresh the page and try again.";
            if (response.ok && !result.continueContext) {
                previousIds = [];
                history = [];
            }
            if (response.ok && result.products.length) {
                history = [...history, question].slice(-3);
                previousIds = result.products.map(item => item.id);
                if (result.comparison) compare(result.products);
                else cards(result.products);
            }
        } catch {
            reply.textContent = "The assistant couldn't complete this search. Please try again later.";
        } finally {
            send.disabled = clear.disabled = false;
            log.scrollTop = log.scrollHeight;
            input.focus();
        }
    }
})();
