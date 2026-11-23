import { useEffect, useState } from "react";
import { celdApi } from "../api/celdApi";

export default function DashboardPage() {
    const user =
        JSON.parse(
            localStorage.getItem(
                "user"
            ) ?? "null"
        );

    const isStaff =
        user?.role === "Staff";

    const [equipmentCount, setEquipmentCount] =
        useState(0);

    const [studentCount, setStudentCount] =
        useState(0);

    const [reservationCount, setReservationCount] =
        useState(0);

    const [lendingCount, setLendingCount] =
        useState(0);

    const [availableEquipment, setAvailableEquipment] =
        useState(0);

    const [activeLoans, setActiveLoans] =
        useState(0);

    const [recentReservations, setRecentReservations] =
        useState<any[]>([]);

    const [recentLoans, setRecentLoans] =
        useState<any[]>([]);

    useEffect(() => {
        celdApi
            .get("/equipment")
            .then(response =>
                setEquipmentCount(
                    response.data.length
                ));

        celdApi
            .get("/students")
            .then(response =>
                setStudentCount(
                    response.data.length
                ));

        celdApi
            .get("/reservations")
            .then(response => {
                setReservationCount(
                    response.data.length
                );

                setRecentReservations(
                    response.data.slice(0, 5)
                );
            });

        celdApi
            .get("/lending")
            .then(response => {
                setLendingCount(
                    response.data.length
                );

                setRecentLoans(
                    response.data.slice(0, 5)
                );

                setActiveLoans(
                    response.data.filter(
                        (loan: any) =>
                            loan.returnedUtc === null
                    ).length
                );
            });

        celdApi
            .get("/equipment/availability")
            .then(response => {
                setAvailableEquipment(
                    response.data.filter(
                        (equipment: any) =>
                            equipment.isAvailable
                    ).length
                );
            });

    }, []);

    return (
        <div
            className="container mt-4"
            style={{
                color: "#212529"
            }}
        >

            <div
                className="rounded shadow-sm p-4 mb-4 border"
                style={{
                    backgroundColor: "#f8f9fa"
                }}
            >
                <h1
                    className="fw-bold mb-2"
                    style={{
                        color: "#212529"
                    }}
                >
                    Campus Equipment Lending Desk
                </h1>

                <p
                    className="mb-3"
                    style={{
                        color: "#6c757d"
                    }}
                >
                    Equipment Management and Lending System
                </p>

                <div>
                    <strong>
                        Welcome:
                    </strong>{" "}
                    {user?.username}

                    <span className="mx-2">
                        |
                    </span>

                    <strong>
                        Role:
                    </strong>{" "}

                    <span className="badge bg-dark">
                        {user?.role}
                    </span>
                </div>
            </div>

            <div className="card border-success shadow-sm mb-4">
                <div className="card-body">
                    <strong>
                        System Status
                    </strong>

                    <span className="ms-2 text-success fw-semibold">
                        ● Online
                    </span>
                </div>
            </div>

            {user?.role === "Student" && (
                <div className="alert alert-info">
                    <h5 className="text-dark">
                        Student Portal
                    </h5>

                    <p className="mb-0 text-dark">
                        Students may create reservations
                        and review equipment availability.
                    </p>
                </div>
            )}

            <div className="row">

                <div className="col-md-3 mb-4">
                    <div className="card shadow-sm border-0">
                        <div className="card-body">

                            <h6
                                className="fw-semibold"
                                style={{
                                    color: "#6c757d"
                                }}
                            >
                                Equipment
                            </h6>

                            <h2 className="fw-bold text-dark">
                                {equipmentCount}
                            </h2>

                        </div>
                    </div>
                </div>

                {isStaff && (
                    <div className="col-md-3 mb-4">
                        <div className="card shadow-sm border-0">
                            <div className="card-body">

                                <h6
                                    className="fw-semibold"
                                    style={{
                                        color: "#6c757d"
                                    }}
                                >
                                    Students
                                </h6>

                                <h2 className="fw-bold text-dark">
                                    {studentCount}
                                </h2>

                            </div>
                        </div>
                    </div>
                )}

                <div className="col-md-3 mb-4">
                    <div className="card shadow-sm border-0">
                        <div className="card-body">

                            <h6
                                className="fw-semibold"
                                style={{
                                    color: "#6c757d"
                                }}
                            >
                                Reservations
                            </h6>

                            <h2 className="fw-bold text-dark">
                                {reservationCount}
                            </h2>

                        </div>
                    </div>
                </div>

                {isStaff && (
                    <div className="col-md-3 mb-4">
                        <div className="card shadow-sm border-0">
                            <div className="card-body">

                                <h6
                                    className="fw-semibold"
                                    style={{
                                        color: "#6c757d"
                                    }}
                                >
                                    Lending
                                </h6>

                                <h2 className="fw-bold text-dark">
                                    {lendingCount}
                                </h2>

                            </div>
                        </div>
                    </div>
                )}

            </div>

            {isStaff && (
                <div className="row">

                    <div className="col-md-6 mb-4">
                        <div className="card shadow-sm border-0">
                            <div className="card-body">

                                <h6
                                    className="fw-semibold"
                                    style={{
                                        color: "#6c757d"
                                    }}
                                >
                                    Available Equipment
                                </h6>

                                <h2 className="fw-bold text-success">
                                    {availableEquipment}
                                </h2>

                            </div>
                        </div>
                    </div>

                    <div className="col-md-6 mb-4">
                        <div className="card shadow-sm border-0">
                            <div className="card-body">

                                <h6
                                    className="fw-semibold"
                                    style={{
                                        color: "#6c757d"
                                    }}
                                >
                                    Active Loans
                                </h6>

                                <h2 className="fw-bold text-primary">
                                    {activeLoans}
                                </h2>

                            </div>
                        </div>
                    </div>

                </div>
            )}

            <div className="row">

                <div className="col-md-6 mb-4">

                    <div className="card shadow-sm">
                        <div className="card-body">

                            <h4 className="text-dark">
                                Recent Reservation Activity
                            </h4>

                            <ul className="list-group">

                                {recentReservations.map(
                                    reservation => (
                                        <li
                                            key={reservation.id}
                                            className="list-group-item text-dark"
                                        >
                                            <strong>
                                                Student:
                                            </strong>{" "}
                                            {reservation.studentNumber}
                                        </li>
                                    )
                                )}

                            </ul>

                        </div>
                    </div>

                </div>

                <div className="col-md-6 mb-4">

                    <div className="card shadow-sm">
                        <div className="card-body">

                            <h4 className="text-dark">
                                Recent Lending Activity
                            </h4>

                            <ul className="list-group">

                                {recentLoans.map(
                                    loan => (
                                        <li
                                            key={loan.id}
                                            className="list-group-item text-dark"
                                        >
                                            <strong>
                                                Student:
                                            </strong>{" "}
                                            {loan.studentNumber}
                                        </li>
                                    )
                                )}

                            </ul>

                        </div>
                    </div>

                </div>

            </div>

            <div className="card shadow-sm">
                <div className="card-body">

                    <h4 className="text-dark">
                        System Overview
                    </h4>

                    <p className="mb-0 text-dark">
                        CELD manages equipment,
                        students, reservations,
                        lending transactions,
                        equipment returns and
                        availability tracking
                        through a centralized
                        web application.
                    </p>

                </div>
            </div>

            <footer className="text-center mt-5">

                <hr />

                <small
                    style={{
                        color: "#6c757d"
                    }}
                >
                    CELD • Group 7 • Profile A
                </small>

            </footer>

        </div>
    );
}