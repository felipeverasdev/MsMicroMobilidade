async function fetchAllItems(url, params = {}) {
    const items = [];
    let page = 1;
    let hasNext = true;

    while (hasNext) {
        const { data } = await api.get(url, {
            params: { ...params, page, pageSize: 100 }
        });

        if (Array.isArray(data)) {
            return data;
        }

        const pageItems = Array.isArray(data?.items) ? data.items : [];
        items.push(...pageItems);
        hasNext = Boolean(data?.hasNext);
        page += 1;
    }

    return items;
}

function buildPageNumbers(currentPage, totalPages) {
    if (totalPages <= 7) {
        return Array.from({ length: totalPages }, (_, index) => index + 1);
    }

    const pages = [1];
    const start = Math.max(2, currentPage - 1);
    const end = Math.min(totalPages - 1, currentPage + 1);

    if (start > 2) {
        pages.push("...");
    }

    for (let page = start; page <= end; page++) {
        pages.push(page);
    }

    if (end < totalPages - 1) {
        pages.push("...");
    }

    pages.push(totalPages);
    return pages;
}

function createPageItem(label, targetPage, { disabled = false, active = false, iconClass = "", ariaLabel = "" } = {}) {
    const li = document.createElement("li");
    li.className = "page-item";

    if (disabled) {
        li.classList.add("disabled");
    }

    if (active) {
        li.classList.add("active");
    }

    if (targetPage === null) {
        const span = document.createElement("span");
        span.className = "page-link";
        span.textContent = label;
        li.appendChild(span);
        return li;
    }

    const button = document.createElement("button");
    button.type = "button";
    button.className = "page-link";
    button.dataset.page = String(targetPage);
    button.disabled = disabled;

    if (iconClass) {
        const icon = document.createElement("i");
        icon.className = `bi ${iconClass}`;
        icon.setAttribute("aria-hidden", "true");
        button.appendChild(icon);
        button.setAttribute("aria-label", ariaLabel || label);
        button.title = ariaLabel || label;
    } else {
        button.textContent = label;
    }

    if (active) {
        button.setAttribute("aria-current", "page");
    }

    li.appendChild(button);
    return li;
}

function createPaginator({ wrapper, list, infoElements, pageSizeSelect, onChange }) {
    let state = {
        page: 1,
        pageSize: Number(pageSizeSelect?.value) || 10,
        totalCount: 0,
        totalPages: 0,
        hasPrevious: false,
        hasNext: false
    };

    function renderInfo() {
        if (!infoElements) {
            return;
        }

        let text = "";

        if (state.totalCount > 0) {
            const start = (state.page - 1) * state.pageSize + 1;
            const end = Math.min(state.page * state.pageSize, state.totalCount);
            text = `Exibindo ${start}/${end} de ${state.totalCount} registros (Página ${state.page}/${state.totalPages}).`;
        }

        infoElements.forEach(element => {
            element.textContent = text;
        });
    }

    function render() {
        renderInfo();

        if (!wrapper || !list) {
            return;
        }

        list.replaceChildren();

        if (state.totalCount === 0 || state.totalPages === 0) {
            wrapper.classList.add("d-none");
            return;
        }

        wrapper.classList.remove("d-none");

        list.appendChild(
            createPageItem("Anterior", state.page - 1, { disabled: !state.hasPrevious, iconClass: "bi-chevron-left", ariaLabel: "Página anterior" })
        );

        const pages = buildPageNumbers(state.page, state.totalPages);
        for (const page of pages) {
            if (page === "...") {
                list.appendChild(createPageItem("...", null, { disabled: true }));
            } else {
                list.appendChild(
                    createPageItem(String(page), page, { active: page === state.page })
                );
            }
        }

        list.appendChild(
            createPageItem("Próxima", state.page + 1, { disabled: !state.hasNext, iconClass: "bi-chevron-right", ariaLabel: "Próxima página" })
        );
    }

    if (list) {
        list.addEventListener("click", (event) => {
            const button = event.target.closest("[data-page]");
            if (!button || button.disabled) {
                return;
            }

            const targetPage = Number(button.dataset.page);
            if (!Number.isInteger(targetPage) || targetPage < 1 || targetPage > state.totalPages || targetPage === state.page) {
                return;
            }

            state.page = targetPage;
            onChange();
        });
    }

    if (pageSizeSelect) {
        pageSizeSelect.addEventListener("change", () => {
            state.pageSize = Number(pageSizeSelect.value) || 10;
            state.page = 1;
            onChange();
        });
    }

    return {
        getParams() {
            return {
                page: state.page,
                pageSize: state.pageSize
            };
        },
        update(data) {
            state = {
                page: data?.page ?? state.page,
                pageSize: data?.pageSize ?? state.pageSize,
                totalCount: data?.totalCount ?? 0,
                totalPages: data?.totalPages ?? 0,
                hasPrevious: Boolean(data?.hasPrevious),
                hasNext: Boolean(data?.hasNext)
            };
            render();
        },
        reset() {
            state.page = 1;
        },
        adjustAfterDelete(currentItemsCount) {
            if (currentItemsCount === 1 && state.page > 1) {
                state.page -= 1;
            }
        },
        clear() {
            state = {
                ...state,
                totalCount: 0,
                totalPages: 0,
                hasPrevious: false,
                hasNext: false
            };
            render();
        }
    };
}
