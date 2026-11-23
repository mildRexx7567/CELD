import { useState } from "react";

export default function LoginPage() {
    const [username, setUsername] =
        useState("");

    const [password, setPassword] =
        useState("");

    const handleLogin = () => {
        if (
            username === "admin" &&
            password === "admin123"
        ) {
            localStorage.setItem(
                "user",
                JSON.stringify({
                    username: "admin",
                    role: "Staff"
                })
            );

            window.location.href =
                "/dashboard";

            return;
        }

        if (
            username === "student1" &&
            password === "student123"
        ) {
            localStorage.setItem(
                "user",
                JSON.stringify({
                    username: "student1",
                    role: "Student"
                })
            );

            window.location.href =
                "/dashboard";

            return;
        }

        alert(
            "Invalid username or password."
        );
    };

    return (
        <div
            className="container-fluid vh-100 d-flex justify-content-center align-items-center"
            style={{
                backgroundColor: "#141b2d"
            }}
        >
            <div
                className="card border-0 shadow-lg"
                style={{
                    width: "100%",
                    maxWidth: "400px",
                    borderRadius: "12px"
                }}
            >
                <div className="card-body p-4">

                    <div className="text-center mb-4">

                        <h3
                            className="fw-bold mb-1"
                            style={{
                                color: "#212529"
                            }}
                        >
                            CELD
                        </h3>

                        <small
                            style={{
                                color: "#6c757d"
                            }}
                        >
                            Campus Equipment Lending Desk
                        </small>

                    </div>

                    <div className="mb-3">

                        <label className="form-label fw-semibold">
                            Username
                        </label>

                        <input
                            type="text"
                            className="form-control form-control-sm"
                            placeholder="Enter username"
                            value={username}
                            onChange={(e) =>
                                setUsername(
                                    e.target.value
                                )
                            }
                        />

                    </div>

                    <div className="mb-4">

                        <label className="form-label fw-semibold">
                            Password
                        </label>

                        <input
                            type="password"
                            className="form-control form-control-sm"
                            placeholder="Enter password"
                            value={password}
                            onChange={(e) =>
                                setPassword(
                                    e.target.value
                                )
                            }
                        />

                    </div>

                    <button
                        className="btn btn-dark w-100"
                        onClick={handleLogin}
                    >
                        Sign In
                    </button>

                    <hr />

                    <div
                        className="small"
                        style={{
                            color: "#6c757d"
                        }}
                    >
                        <strong>
                            Demo Accounts
                        </strong>

                        <br />
                        <br />

                        <strong>
                            Staff
                        </strong>

                        <br />

                        Username: admin

                        <br />

                        Password: admin123

                        <br />
                        <br />

                        <strong>
                            Student
                        </strong>

                        <br />

                        Username: student1

                        <br />

                        Password: student123

                    </div>

                </div>
            </div>
        </div>
    );
}