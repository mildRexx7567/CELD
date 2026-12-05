import { useEffect, useState } from "react";
import { celdApi } from "../api/celdApi";

type Reservation = {
    id: string;
    equipmentItemId: string;
    studentNumber: string;
    reservedFromUtc: string;
    reservedUntilUtc: string;
    status: string;
};

type Equipment = {
    id: string;
    assetTag: string;
    name: string;
};

type Student = {
    studentNumber: string;
    firstName: string;
    lastName: string;
};

export default function ReservationsPage() {

    const user =
        JSON.parse(
            localStorage.getItem(
                "user"
            ) ?? "null"
        );

    const isStaff =
        user?.role === "Staff";

    const isStudent =
        user?.role === "Student";

    const [reservations, setReservations] =
        useState<Reservation[]>([]);

    const [equipmentList, setEquipmentList] =
        useState<Equipment[]>([]);

    const [students, setStudents] =
        useState<Student[]>([]);

    const [equipmentItemId, setEquipmentItemId] =
        useState("");

    const [studentNumber, setStudentNumber] =
        useState("");

    const [reservedFromUtc, setReservedFromUtc] =
        useState("");

    const [reservedUntilUtc, setReservedUntilUtc] =
        useState("");

    const loadReservations = () => {
        celdApi
            .get("/reservations")
            .then(response =>
                setReservations(
                    response.data
                ));
    };

    useEffect(() => {
        loadReservations();

        celdApi
            .get("/equipment")
            .then(response =>
                setEquipmentList(
                    response.data
                ));

        if (isStaff) {
            celdApi
                .get("/students")
                .then(response =>
                    setStudents(response.data));
        }
    }, []);

    const createReservation = async () => {
        try {
            await celdApi.post(
                "/reservations",
                {
                    equipmentItemId,
                    studentNumber: isStudent ? user.studentNumber : studentNumber,
                    reservedFromUtc: new Date(reservedFromUtc).toISOString(),
                    reservedUntilUtc: new Date(reservedUntilUtc).toISOString()
                });

            setEquipmentItemId("");
            setStudentNumber("");
            setReservedFromUtc("");
            setReservedUntilUtc("");

            loadReservations();
        }
        catch {
            alert(
                "Unable to create reservation."
            );
        }
    };

    const cancelReservation = async (
        id: string
    ) => {
        if (
            !window.confirm(
                "Cancel this reservation?"
            )
        ) {
            return;
        }

        try {
    await celdApi.delete(`/reservations/${id}`);
    loadReservations();
}
catch {
    alert("Unable to cancel reservation.");
    loadReservations();
}
    };

    const equipmentName = (
        equipmentId: string
    ) => {
        const equipment =
            equipmentList.find(
                e =>
                    e.id ===
                    equipmentId
            );

        return equipment
            ? `${equipment.assetTag} - ${equipment.name}`
            : equipmentId;
    };

    return (
        <div className="container mt-4">

            <h1>
                {isStaff
                    ? "Reservation Management"
                    : "My Reservations"}
            </h1>

            <div className="card shadow p-3 mb-4">

                <h3>
                    Create Reservation
                </h3>

                {isStudent && (
                    <div className="alert alert-info">
                        Students may create
                        reservations but are not
                        allowed to cancel existing
                        reservations.
                    </div>
                )}

                <select
                    className="form-select mb-2"
                    value={equipmentItemId}
                    onChange={e =>
                        setEquipmentItemId(
                            e.target.value
                        )
                    }
                >
                    <option value="">
                        Select Equipment
                    </option>

                    {equipmentList.map(
                        equipment => (
                            <option
                                key={
                                    equipment.id
                                }
                                value={
                                    equipment.id
                                }
                            >
                                {
                                    equipment.assetTag
                                }
                                {" - "}
                                {
                                    equipment.name
                                }
                            </option>
                        )
                    )}
                </select>

                {isStaff && (
                    <select
                    className="form-select mb-2"
                    value={studentNumber}
                    onChange={e =>
                        setStudentNumber(
                            e.target.value
                        )
                    }
                >
                    <option value="">
                        Select Student
                    </option>

                    {students.map(
                        student => (
                            <option
                                key={
                                    student.studentNumber
                                }
                                value={
                                    student.studentNumber
                                }
                            >
                                {
                                    student.studentNumber
                                }
                                {" - "}
                                {
                                    student.firstName
                                }
                                {" "}
                                {
                                    student.lastName
                                }
                            </option>
                        )
                    )}
                </select>
                )}

                {isStudent && (
                    <div className="mb-2">
                        <label className="form-label">
                            Student Number
                        </label>
                        <input
                            className="form-control"
                            value={user?.studentNumber ?? ""}
                            readOnly
                        />
                    </div>
                )}

                <input
                    type="datetime-local"
                    className="form-control mb-2"
                    value={reservedFromUtc}
                    onChange={e =>
                        setReservedFromUtc(
                            e.target.value
                        )
                    }
                />

                <input
                    type="datetime-local"
                    className="form-control mb-3"
                    value={reservedUntilUtc}
                    onChange={e =>
                        setReservedUntilUtc(
                            e.target.value
                        )
                    }
                />

                <button
                    className="btn btn-success"
                    onClick={
                        createReservation
                    }
                >
                    Create Reservation
                </button>

            </div>

            <div className="card shadow">

                <div className="card-body">

                    <h3>
                        Reservation History
                    </h3>

                    <table className="table table-striped table-hover">

                        <thead>
                            <tr>
                                <th>
                                    Student
                                </th>

                                <th>
                                    Equipment
                                </th>

                                <th>
                                    From
                                </th>

                                <th>
                                    Until
                                </th>

                                <th>Status</th><th>Actions</th>
                            </tr>
                        </thead>

                        <tbody>

                            {reservations.map(
                                r => (
                                    <tr
                                        key={r.id}
                                    >
                                        <td>
                                            <span className="badge bg-primary">
                                                {
                                                    r.studentNumber
                                                }
                                            </span>
                                        </td>

                                        <td>
                                            {
                                                equipmentName(
                                                    r.equipmentItemId
                                                )
                                            }
                                        </td>

                                        <td>
                                            {new Date(
                                                r.reservedFromUtc
                                            ).toLocaleString()}
                                        </td>

                                        <td>
                                            {new Date(
                                                r.reservedUntilUtc
                                            ).toLocaleString()}
                                        </td>

                                        <td>
    <span className={`badge ${
        r.status === "Reserved" ? "bg-primary" :
        r.status === "CheckedOut" ? "bg-warning text-dark" :
        r.status === "Returned" ? "bg-success" :
        r.status === "Cancelled" ? "bg-danger" :
        "bg-secondary"
    }`}>
        {r.status}
    </span>
</td>
<td>
    {isStaff && r.status === "Reserved" && (
        <button
                                                    className="btn btn-danger btn-sm"
                                                    onClick={() =>
                                                        cancelReservation(
                                                            r.id
                                                        )
                                                    }
                                                >
                                                    Cancel
                                                </button>
                                            )}

                                        </td>

                                    </tr>
                                )
                            )}

                        </tbody>

                    </table>

                </div>

            </div>

        </div>
    );
}




