import { celdApi } from "../api/celdApi";
import {
    Link,
    useNavigate
} from "react-router-dom";

export default function Navbar() {
    const navigate =
        useNavigate();

    const user =
        JSON.parse(
            localStorage.getItem(
                "user"
            ) ?? "null"
        );

    const role =
        user?.role;

    const logout = async () => {
        try {
            await celdApi.post("/auth/logout");
        } catch {
            alert("Server logout could not be confirmed.");
        } finally {
            sessionStorage.removeItem("token");
            localStorage.removeItem("user");

            navigate("/login", { replace: true });

            window.location.reload();
        }
    };

    return (
        <nav className="navbar navbar-expand-lg navbar-dark bg-dark shadow">
            <div className="container">

                <Link
                    className="navbar-brand fw-bold"
                    to="/dashboard"
                >
                    CELD
                </Link>

                <div className="navbar-nav">

                    <Link
                        className="nav-link"
                        to="/dashboard"
                    >
                        Dashboard
                    </Link>

                    {role === "Staff" && (
                        <>
                            <Link
                                className="nav-link"
                                to="/equipment"
                            >
                                Equipment
                            </Link>

                            <Link
                                className="nav-link"
                                to="/students"
                            >
                                Students
                            </Link>

                            <Link
                                className="nav-link"
                                to="/lending"
                            >
                                Lending
                            </Link>
                        </>
                    )}

                    <Link
                        className="nav-link"
                        to="/reservations"
                    >
                        Reservations
                    </Link>

                </div>

                <div className="d-flex align-items-center">

                    {user && (
                        <>
                            <span className="text-light me-3">

                                {user.username}

                                {" | "}

                                {user.role}

                            </span>

                            <button
                                className="btn btn-outline-light btn-sm"
                                onClick={logout}
                            >
                                Logout
                            </button>
                        </>
                    )}

                </div>

            </div>
        </nav>
    );
}
