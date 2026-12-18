const loginForm = document.getElementById("login-form");

async function handleLogin(event) {
    event.preventDefault();
    const form = new FormData(loginForm);
    const btn = document.getElementById('btn-login');

    const payload = {
        email: String(form.get("email") || "").trim(),
        password: String(form.get("password") || "")
    };

    setLoading(btn, true, "Entrando...");

    try {
        const { data } = await api.post("/api/v1/auth/login", payload);
        setAuth(data);
        window.location.href = "/";
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(btn, false);
    }
}

if (loginForm) {
    loginForm.addEventListener("submit", handleLogin);
}
