document.addEventListener("DOMContentLoaded", () => {
    const form = document.getElementById("chatForm");
    const input = document.getElementById("chatInput");
    const messages = document.getElementById("chatMessages");
    const errorBox = document.getElementById("chatError");
    const buttons = document.querySelectorAll("[data-prompt], #chatForm button");
    const money = new Intl.NumberFormat("en-US", { style: "currency", currency: "ILS" });

    // Creates an element. Text is always set with textContent, so HTML inside a message
    // is shown as plain text and never runs (protection against XSS).
    const create = (tag, className, text) => {
        const element = document.createElement(tag);
        element.className = className;
        if (text !== undefined) {
            element.textContent = text;
        }
        return element;
    };

    // dir="auto": the browser picks right-to-left for Hebrew and left-to-right for English.
    const createText = (className, text) => {
        const element = create("div", className, text);
        element.dir = "auto";
        return element;
    };

    const addMessage = (element) => {
        messages.append(element);
        messages.scrollTop = messages.scrollHeight;
    };

    const createProductCard = (product) => {
        const card = create("a", "chat-product");
        card.href = product.detailsUrl;

        const image = create("img", "thumb");
        image.src = product.imageUrl;
        image.alt = "";

        const info = create("span", "flex-grow-1");
        info.append(
            create("span", "d-block fw-semibold", product.name),
            create("span", "d-block small text-secondary", product.categoryName)
        );

        const price = create("span", "text-end text-nowrap");
        price.append(create("span", product.hasActiveDiscount ? "fw-semibold price-sale" : "fw-semibold", money.format(product.effectivePrice)));
        if (product.hasActiveDiscount) {
            price.append(" ", create("del", "small text-secondary d-block d-sm-inline", money.format(product.price)));
        }
        price.append(product.stockQuantity > 0
            ? create("span", "d-block small text-secondary", `${product.stockQuantity} in stock`)
            : create("span", "d-block small text-danger", "Out of stock"));

        card.append(image, info, price);
        return card;
    };

    const createReply = (reply) => {
        const bubble = create("div", "chat-bubble chat-assistant");
        bubble.append(createText("chat-answer", reply.answer));
        reply.products.forEach((product) => bubble.append(createProductCard(product)));
        bubble.append(create("div", "small text-secondary mt-2", reply.mode));
        return bubble;
    };

    const createLoading = () => {
        const bubble = create("div", "chat-bubble chat-assistant");
        const spinner = create("span", "spinner-border spinner-border-sm me-2");
        spinner.setAttribute("aria-hidden", "true");
        bubble.append(spinner, "Looking through the catalog...");
        return bubble;
    };

    const ask = async (question) => {
        errorBox.textContent = "";
        if (!question) {
            errorBox.textContent = "Please type a question first.";
            return;
        }

        // FormData(form) includes the hidden anti-forgery token.
        const data = new FormData(form);
        data.set("message", question);

        const loading = createLoading();
        addMessage(createText("chat-bubble chat-user", question));
        addMessage(loading);
        input.value = "";
        buttons.forEach((button) => { button.disabled = true; });

        try {
            const response = await fetch(form.action, { method: "POST", body: data });
            if (response.ok) {
                addMessage(createReply(await response.json()));
            } else {
                // Validation errors come as JSON. Anything else (e.g. an expired page) has no message for us.
                const problem = await response.json().catch(() => ({}));
                errorBox.textContent = problem.error ?? "Something went wrong. Please refresh the page and try again.";
            }
        } catch {
            errorBox.textContent = "Could not reach the server. Please try again.";
        } finally {
            loading.remove();
            buttons.forEach((button) => { button.disabled = false; });
            input.focus();
        }
    };

    form.addEventListener("submit", (event) => {
        event.preventDefault();
        if (!form.querySelector("button").disabled) {
            ask(input.value.trim());
        }
    });

    document.querySelectorAll("[data-prompt]").forEach((button) => {
        button.addEventListener("click", () => ask(button.dataset.prompt));
    });
});
