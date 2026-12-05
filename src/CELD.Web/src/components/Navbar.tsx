import { useAuth } from "../context/AuthContext";
import { Link, useNavigate } from "react-router-dom";

export default function Navbar() {
    const navigate = useNavigate();

    const {
        user,
        loading,
        isAuthenticated,
        isStaff,
        logout: closeSession
    } = useAuth();

    const logout = async () => {
        try {
            await closeSession();
            navigate("/", { replace: true });
        } catch {
            alert("Server logout could not be confirmed. Please try again.");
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

                    {loading ? null : isAuthenticated && user ? (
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
