import {
    createContext,
    useContext,
    useEffect,
    useState
} from "react";

import type { ReactNode } from "react";
import { celdApi } from "../api/celdApi";

export interface AuthUser {
    username: string;
    role: "Staff" | "Student";
    studentNumber: string | null;
}

interface AuthContextValue {
    user: AuthUser | null;
    loading: boolean;
    error: string | null;
    isAuthenticated: boolean;
    isStaff: boolean;
    login: (
        username: string,
        password: string
    ) => Promise<void>;
    logout: () => Promise<void>;
    refreshUser: () => Promise<void>;
}

const AuthContext =
    createContext<AuthContextValue | undefined>(
        undefined
    );

export function AuthProvider({
    children
}: {
    children: ReactNode;
}) {
    const [user, setUser] =
        useState<AuthUser | null>(null);

    const [loading, setLoading] =
        useState(true);

    const [error, setError] =
        useState<string | null>(null);

    const refreshUser = async () => {
        setLoading(true);
        setError(null);

        sessionStorage.removeItem("token");
        localStorage.removeItem("user");

        try {
            const response =
                await celdApi.get<AuthUser>("/auth/me");

            setUser(response.data);
        } catch (err) {
            setUser(null);

            const status = (
                err as {
                    response?: { status?: number }
                }
            ).response?.status;

            if (status !== 401) {
                setError(
                    "Unable to verify your session."
                );
            }
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        void refreshUser();
    }, []);

    const login = async (
        username: string,
        password: string
    ) => {
        await celdApi.post("/auth/login", {
            username,
            password
        });

        const response =
            await celdApi.get<AuthUser>("/auth/me");

        setUser(response.data);
        setError(null);
    };

    const logout = async () => {
        await celdApi.post("/auth/logout");
        setUser(null);
        sessionStorage.removeItem("token");
        localStorage.removeItem("user");
    };

    return (
        <AuthContext.Provider
            value={{
                user,
                loading,
                error,
                isAuthenticated: user !== null,
                isStaff: user?.role === "Staff",
                login,
                logout,
                refreshUser
            }}
        >
            {children}
        </AuthContext.Provider>
    );
}

export function useAuth() {
    const context = useContext(AuthContext);

    if (!context) {
        throw new Error(
            "useAuth must be used inside AuthProvider"
        );
    }

    return context;
}
