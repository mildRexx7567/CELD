import axios from "axios";

export const celdApi = axios.create({
    baseURL: "/api",
    withCredentials: true
});

celdApi.interceptors.request.use((config) => {
    config.headers["X-CELD-CSRF"] = "1";
    return config;
});

celdApi.interceptors.response.use(
    (response) => response,
    (error) => {
        if (
            error.response?.status === 401 &&
            !error.config?.url?.includes("/auth/login") &&
            !error.config?.url?.includes("/auth/me")
        ) {
            sessionStorage.removeItem("token");
            localStorage.removeItem("user");

            window.location.href = "/login";
        }

        return Promise.reject(error);
    }
);
