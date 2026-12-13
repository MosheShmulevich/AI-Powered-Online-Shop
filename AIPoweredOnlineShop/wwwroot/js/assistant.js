(() => {
    const log = document.getElementById("conversation");
    const form = document.getElementById("ask-form");
    const input = document.getElementById("question");
    const clear = document.getElementById("clear-chat");
    const send = form.querySelector("button");
    const money = new Intl.NumberFormat("en-IL", { style: "currency", currency: "ILS" });
    let previousIds = [];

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
        add(parent, "a", "View product", "btn btn-outline-primary btn-sm").href =
            log.dataset.details + "/" + encodeURIComponent(item.id);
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
            add(card, "p", item.specifications || "Not specified", "small");
            price(add(card, "p", ""), item);
            link(card, item);
        }
    }

    function compare(products) {
        const table = add(add(log, "div", "", "table-responsive"), "table", "", "table table-striped");
        for (const field of ["Product", "Category", "Price", "Specifications", "Details"]) {
            const row = add(table, "tr", "");
            add(row, "th", field).scope = "row";
            for (const item of products) {
                const cell = add(row, "td", "");
                if (field === "Price") price(cell, item);
                else if (field === "Details") link(cell, item);
                else cell.textContent = field === "Product" ? item.name :
                    item[field.toLowerCase()] || "Not specified";
            }
        }
    }

    clear.onclick = () => {
        previousIds = [];
        log.replaceChildren();
        input.value = "";
        input.focus();
    };
    document.querySelectorAll("#suggestions button").forEach(button => {
        button.onclick = () => { input.value = button.textContent; input.focus(); };
    });

    form.addEventListener("submit", async event => {
        event.preventDefault();
        const question = input.value.trim();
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
                body: JSON.stringify({ question, previousIds }),
                signal: AbortSignal.timeout(25000)
            });
            if (response.status === 429) {
                reply.textContent = "Too many questions. Please wait a minute and try again.";
                return;
            }
            const result = await response.json();
            reply.textContent = result.message || "Please refresh the page and try again.";
            if (response.ok && result.products.length) {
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
    });
})();
