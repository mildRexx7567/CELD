import { celdApi } from "../api/celdApi";
import { Link, useNavigate } from "react-router-dom";

export default function Navbar() {
    const navigate = useNavigate();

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

    const logout = async () => {
        try {
            await celdApi.post("/auth/logout");
        } catch {
            alert("Server logout could not be confirmed.");
        } finally {
            sessionStorage.removeItem("token");
            localStorage.removeItem("user");

            navigate("/", { replace: true });
            window.location.reload();
        }
    };

    return (
        <nav className="navbar navbar-expand-lg navbar-dark bg-dark shadow">
            <div className="container flex-wrap">

                <Link
                    className="navbar-brand fw-bold"
                    to="/"
                >
                    CELD
                </Link>

                <div className="navbar-nav flex-row flex-wrap gap-2">

                    <Link className="nav-link" to="/catalog">
                        Catalog
                    </Link>

                    {isAuthenticated && (
                        <>
                            <Link className="nav-link" to="/dashboard">
                                Dashboard
                            </Link>

                            <Link className="nav-link" to="/reservations">
                                {isStaff ? "Reservations" : "My Reservations"}
                            </Link>
                        </>
                    )}

                    {isStaff && (
                        <>
                            <Link className="nav-link" to="/equipment">
                                Equipment Management
                            </Link>

                            <Link className="nav-link" to="/students">
                                Students
                            </Link>

                            <Link className="nav-link" to="/lending">
                                Lending
                            </Link>
                        </>
                    )}

                </div>

                <div className="d-flex align-items-center">

                    {isAuthenticated ? (
                        <>
                            <span className="text-light me-3">
                                {user.username} | {user.role}
                            </span>

                            <button
                                className="btn btn-outline-light btn-sm"
                                onClick={logout}
                            >
                                Logout
                            </button>
                        </>
                    ) : (
                        <Link
                            className="btn btn-outline-light btn-sm"
                            to="/login"
                        >
                            Login
                        </Link>
                    )}

                </div>

            </div>
        </nav>
    );
}
