import type { ReactNode } from "react";
import { Navigate } from "react-router-dom";
import { useAuth } from "../context/AuthContext";

export default function ProtectedRoute({
    children,
    staffOnly = false
}: {
    children: ReactNode;
    staffOnly?: boolean;
}) {
    const {
        loading,
        error,
        isAuthenticated,
        isStaff,
        refreshUser
    } = useAuth();

    if (loading) {
        return (
            <div className="container mt-4" role="status">
                Verifying session...
            </div>
        );
    }

    if (error) {
        return (
            <div className="container mt-4" role="alert">
                <p>{error}</p>
                <button
                    className="btn btn-primary"
                    onClick={() => void refreshUser()}
                >
                    Retry
                </button>
            </div>
        );
    }

    if (!isAuthenticated) {
        return <Navigate to="/login" replace />;
    }

    if (staffOnly && !isStaff) {
        return <Navigate to="/dashboard" replace />;
    }

    return <>{children}</>;
}
