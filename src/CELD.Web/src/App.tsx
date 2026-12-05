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

export default function App() {
    const user = JSON.parse(
        localStorage.getItem("user") ?? "null"
    );

    const token = sessionStorage.getItem("token");

    const isAuthenticated = Boolean(
        token && user &&
        (user.role === "Staff" || user.role === "Student")
    );

    const isStaff =
        isAuthenticated && user?.role === "Staff";

    return (
        <BrowserRouter>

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
                    element={
                        isAuthenticated
                            ? <Navigate to="/dashboard" replace />
                            : <LoginPage />
                    }
                />

                <Route
                    path="/dashboard"
                    element={
                        isAuthenticated
                            ? <DashboardPage />
                            : <Navigate to="/login" replace />
                    }
                />

                <Route
                    path="/equipment"
                    element={
                        !isAuthenticated
                            ? <Navigate to="/login" replace />
                            : isStaff
                                ? <EquipmentPage />
                                : <Navigate to="/dashboard" replace />
                    }
                />

                <Route
                    path="/students"
                    element={
                        !isAuthenticated
                            ? <Navigate to="/login" replace />
                            : isStaff
                                ? <StudentsPage />
                                : <Navigate to="/dashboard" replace />
                    }
                />

                <Route
                    path="/reservations"
                    element={
                        isAuthenticated
                            ? <ReservationsPage />
                            : <Navigate to="/login" replace />
                    }
                />

                <Route
                    path="/lending"
                    element={
                        !isAuthenticated
                            ? <Navigate to="/login" replace />
                            : isStaff
                                ? <LendingPage />
                                : <Navigate to="/dashboard" replace />
                    }
                />

                <Route
                    path="*"
                    element={<Navigate to="/" replace />}
                />

            </Routes>

        </BrowserRouter>
    );
}



