import {
    BrowserRouter,
    Routes,
    Route
} from "react-router-dom";

import DashboardPage from "./pages/DashboardPage";
import EquipmentPage from "./pages/EquipmentPage";
import StudentsPage from "./pages/StudentsPage";
import ReservationsPage from "./pages/ReservationsPage";
import LendingPage from "./pages/LendingPage";
import LoginPage from "./pages/LoginPage";

import Navbar from "./components/Navbar";

export default function App() {
    const user =
        JSON.parse(
            localStorage.getItem(
                "user"
            ) ?? "null"
        );

    return (
        <BrowserRouter>

            {user && <Navbar />}

            <Routes>

                <Route
                    path="/"
                    element={
                        user
                            ? (
                                <DashboardPage />
                            )
                            : (
                                <LoginPage />
                            )
                    }
                />

                <Route
                    path="/login"
                    element={
                        <LoginPage />
                    }
                />

                <Route
                    path="/dashboard"
                    element={
                        user
                            ? (
                                <DashboardPage />
                            )
                            : (
                                <LoginPage />
                            )
                    }
                />

                <Route
                    path="/equipment"
                    element={
                        user
                            ? (
                                <EquipmentPage />
                            )
                            : (
                                <LoginPage />
                            )
                    }
                />

                <Route
                    path="/students"
                    element={
                        user
                            ? (
                                <StudentsPage />
                            )
                            : (
                                <LoginPage />
                            )
                    }
                />

                <Route
                    path="/reservations"
                    element={
                        user
                            ? (
                                <ReservationsPage />
                            )
                            : (
                                <LoginPage />
                            )
                    }
                />

                <Route
                    path="/lending"
                    element={
                        user
                            ? (
                                <LendingPage />
                            )
                            : (
                                <LoginPage />
                            )
                    }
                />

            </Routes>

        </BrowserRouter>
    );
}