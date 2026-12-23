document.addEventListener("DOMContentLoaded", () => {
    const root = document.querySelector("[data-crud-prefix]");
    if (!root) {
        return;
    }

    const prefix = root.dataset.crudPrefix;
    const entityLabel = root.dataset.entityLabel;
    const searchForm = document.getElementById(`${prefix}-search-form`);
    const searchInput = document.getElementById(`${prefix}-search`);
    const filterInput = document.getElementById(`${prefix}-filter`);
    const tableContainer = document.getElementById(`${prefix}-table-container`);
    const modalPlaceholder = document.getElementById("modal-placeholder");
    const message = document.getElementById(`${prefix}-operation-message`);
    let currentPage = Number(tableContainer.querySelector("[data-current-page]")?.dataset.currentPage || 1);
    let latestTableRequest = 0;

    function showMessage(text, isError) {
        message.textContent = text;
        message.classList.remove("d-none", "alert-success", "alert-danger");
        message.classList.add(isError ? "alert-danger" : "alert-success");
    }

    function clearMessage() {
        message.classList.add("d-none");
        message.textContent = "";
    }

    async function loadTable(page) {
        const requestNumber = ++latestTableRequest;
        const url = new URL(root.dataset.tableUrl, window.location.origin);
        url.searchParams.set("searchTerm", searchInput.value.trim());
        if (filterInput.value) {
            url.searchParams.set(root.dataset.filterParam, filterInput.value);
        }
        url.searchParams.set("page", String(page));

        const response = await fetch(url, {
            headers: { "X-Requested-With": "XMLHttpRequest" }
        });
        const html = await response.text();
        if (requestNumber !== latestTableRequest) {
            return;
        }
        if (!response.ok) {
            throw new Error(`Không thể tải danh sách ${entityLabel}.`);
        }

        tableContainer.innerHTML = html;
        const pageElement = tableContainer.querySelector("[data-current-page]");
        currentPage = Number(pageElement?.dataset.currentPage || 1);
    }

    async function openModal(url) {
        clearMessage();
        const response = await fetch(url, {
            headers: { "X-Requested-With": "XMLHttpRequest" }
        });
        if (!response.ok) {
            throw new Error(`Không thể tải nội dung thao tác ${entityLabel}.`);
        }

        modalPlaceholder.innerHTML = await response.text();
        const modalElement = modalPlaceholder.querySelector(".modal");
        if (!modalElement) {
            modalPlaceholder.replaceChildren();
            throw new Error("Nội dung hộp thoại không hợp lệ.");
        }

        modalElement.addEventListener("hidden.bs.modal", () => {
            if (modalPlaceholder.contains(modalElement)) {
                modalPlaceholder.replaceChildren();
            }
        }, { once: true });

        const form = modalElement.querySelector("form");
        if (form?.querySelector("[data-val='true']")) {
            if (!window.jQuery?.validator?.unobtrusive) {
                modalPlaceholder.replaceChildren();
                throw new Error("Không thể tải chức năng kiểm tra dữ liệu.");
            }
            window.jQuery.validator.unobtrusive.parse(form);
            const validator = window.jQuery(form).data("validator");
            if (!validator) {
                modalPlaceholder.replaceChildren();
                throw new Error("Không thể khởi tạo kiểm tra dữ liệu.");
            }
            const revalidateField = (event) => {
                const field = event.target;
                if ((field instanceof HTMLInputElement || field instanceof HTMLSelectElement) &&
                    Object.prototype.hasOwnProperty.call(validator.submitted, field.name)) {
                    validator.element(field);
                }
            };
            form.addEventListener("input", revalidateField);
            form.addEventListener("change", revalidateField);
            validator.settings.submitHandler = (validatedForm, event) => {
                event.preventDefault();
                void submitForm(validatedForm);
                return false;
            };
        } else if (form) {
            form.addEventListener("submit", (event) => {
                event.preventDefault();
                void submitForm(form);
            });
        }

        bootstrap.Modal.getOrCreateInstance(modalElement).show();
    }

    function showValidationErrors(form, errors) {
        const summary = form.querySelector("[data-valmsg-summary='true']");
        if (summary) {
            summary.replaceChildren();
        }

        form.querySelectorAll("[data-valmsg-for]").forEach((element) => {
            element.textContent = "";
        });

        for (const [field, messages] of Object.entries(errors || {})) {
            if (!field) {
                if (summary) {
                    const list = document.createElement("ul");
                    for (const text of messages) {
                        const item = document.createElement("li");
                        item.textContent = text;
                        list.appendChild(item);
                    }
                    summary.appendChild(list);
                }
                continue;
            }

            const validationMessage = Array.from(form.querySelectorAll("[data-valmsg-for]"))
                .find((element) => element.dataset.valmsgFor.toLowerCase() === field.toLowerCase());
            if (validationMessage) {
                validationMessage.textContent = messages.join(" ");
            } else if (summary) {
                const list = summary.querySelector("ul") || document.createElement("ul");
                const item = document.createElement("li");
                item.textContent = messages.join(" ");
                list.appendChild(item);
                if (!list.parentElement) {
                    summary.appendChild(list);
                }
            }
        }
    }

    async function submitForm(form) {
        const submitButton = form.querySelector("button[type='submit']");
        if (submitButton) {
            submitButton.disabled = true;
        }

        try {
            const response = await fetch(form.action, {
                method: "POST",
                body: new FormData(form),
                headers: { "X-Requested-With": "XMLHttpRequest" }
            });
            const responseText = await response.text();
            let result;
            try {
                result = responseText ? JSON.parse(responseText) : {};
            } catch {
                throw new Error("Máy chủ trả về phản hồi không hợp lệ.");
            }

            if (!response.ok) {
                if (response.status === 400 && result.errors) {
                    showValidationErrors(form, result.errors);
                }
                throw new Error(result.message || "Không thể hoàn tất thao tác.");
            }

            const modalElement = form.closest(".modal");
            bootstrap.Modal.getInstance(modalElement)?.hide();
            showMessage(result.message || `Đã cập nhật ${entityLabel}.`, false);
            await loadTable(currentPage);
        } catch (error) {
            const text = error.message || `Đã xảy ra lỗi khi thao tác với ${entityLabel}.`;
            const summary = form.querySelector("[data-valmsg-summary='true']");
            if (summary && !summary.textContent.trim()) {
                summary.textContent = text;
            }
            showMessage(text, true);
        } finally {
            if (submitButton) {
                submitButton.disabled = false;
            }
        }
    }

    searchForm.addEventListener("submit", async (event) => {
        event.preventDefault();
        clearMessage();
        try {
            await loadTable(1);
        } catch (error) {
            showMessage(error.message, true);
        }
    });

    filterInput.addEventListener("change", () => searchForm.requestSubmit());

    tableContainer.addEventListener("click", async (event) => {
        const target = event.target instanceof Element ? event.target.closest("a") : null;
        if (!target) {
            return;
        }

        const pageItem = target.closest(".page-item");
        if (pageItem?.classList.contains("disabled")) {
            event.preventDefault();
            return;
        }

        if (target.hasAttribute("data-page")) {
            event.preventDefault();
            clearMessage();
            try {
                await loadTable(Number(target.dataset.page));
            } catch (error) {
                showMessage(error.message, true);
            }
            return;
        }

        const modalUrl = target.dataset.modalUrl;
        if (modalUrl) {
            event.preventDefault();
            try {
                await openModal(modalUrl);
            } catch (error) {
                showMessage(error.message, true);
            }
        }
    });

    root.addEventListener("click", async (event) => {
        const target = event.target instanceof Element
            ? event.target.closest("[data-modal-url]")
            : null;
        if (!target || tableContainer.contains(target)) {
            return;
        }

        try {
            await openModal(target.dataset.modalUrl);
        } catch (error) {
            showMessage(error.message, true);
        }
    });
});
