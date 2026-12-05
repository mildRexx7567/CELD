import {
    BrowserRouter,
    Routes,
    Route,
    Navigate
} from "react-router-dom";

import DashboardPage from "./pages/DashboardPage";
import EquipmentPage from "./pages/EquipmentPage";
import StudentsPage from "./pages/StudentsPage";
import ReservationsPage from "./pages/ReservationsPage";
import LendingPage from "./pages/LendingPage";
import LoginPage from "./pages/LoginPage";
import CatalogPage from "./pages/CatalogPage";
import EquipmentDetailPage from "./pages/EquipmentDetailPage";

import Navbar from "./components/Navbar";
import ProtectedRoute from "./components/ProtectedRoute";
import {
    AuthProvider,
    useAuth
} from "./context/AuthContext";

function LoginRoute() {
    const { loading, isAuthenticated } = useAuth();

    if (loading) {
        return (
            <div className="container mt-4" role="status">
                Verifying session...
            </div>
        );
    }

    return isAuthenticated
        ? <Navigate to="/dashboard" replace />
        : <LoginPage />;
}

export default function App() {
    return (
        <BrowserRouter>
            <AuthProvider>
                <Navbar />

                <Routes>
                    <Route
                        path="/"
                        element={<CatalogPage />}
                    />

                    <Route
                        path="/catalog"
                        element={<CatalogPage />}
                    />

                    <Route
                        path="/catalog/:id"
                        element={<EquipmentDetailPage />}
                    />

                    <Route
                        path="/login"
                        element={<LoginRoute />}
                    />

                    <Route
                        path="/dashboard"
                        element={
                            <ProtectedRoute>
                                <DashboardPage />
                            </ProtectedRoute>
                        }
                    />

                    <Route
                        path="/equipment"
                        element={
                            <ProtectedRoute staffOnly>
                                <EquipmentPage />
                            </ProtectedRoute>
                        }
                    />

                    <Route
                        path="/students"
                        element={
                            <ProtectedRoute staffOnly>
                                <StudentsPage />
                            </ProtectedRoute>
                        }
                    />

                    <Route
                        path="/reservations"
                        element={
                            <ProtectedRoute>
                                <ReservationsPage />
                            </ProtectedRoute>
                        }
                    />

                    <Route
                        path="/lending"
                        element={
                            <ProtectedRoute staffOnly>
                                <LendingPage />
                            </ProtectedRoute>
                        }
                    />

                    <Route
                        path="*"
                        element={<Navigate to="/" replace />}
                    />
                </Routes>
            </AuthProvider>
        </BrowserRouter>
    );
}
