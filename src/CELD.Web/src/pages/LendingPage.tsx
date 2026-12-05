import { useEffect, useState } from "react";
import { celdApi } from "../api/celdApi";

type LendingTransaction = {
    id: string;
    equipmentItemId: string;
    studentNumber: string;
    checkedOutUtc: string;
    returnedUtc: string | null;
    reservationId: string | null;
};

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

export default function LendingPage() {
    const user = JSON.parse(
        localStorage.getItem("user") ?? "null"
    );

    const isStaff = user?.role === "Staff";

    const [transactions, setTransactions] =
        useState<LendingTransaction[]>([]);

    const [reservations, setReservations] =
        useState<Reservation[]>([]);

    const [equipmentList, setEquipmentList] =
        useState<Equipment[]>([]);

    const [students, setStudents] =
        useState<Student[]>([]);

    const [reservationId, setReservationId] =
        useState("");

    const [busy, setBusy] = useState(false);

    const loadData = async () => {
        const [loans, bookings, equipment, people] =
            await Promise.all([
                celdApi.get("/lending"),
                celdApi.get("/reservations"),
                celdApi.get("/equipment"),
                celdApi.get("/students")
            ]);

        setTransactions(loans.data);
        setReservations(bookings.data);
        setEquipmentList(equipment.data);
        setStudents(people.data);
    };

    useEffect(() => {
        if (isStaff) {
            loadData().catch(() =>
                alert("Unable to load lending data.")
            );
        }
    }, [isStaff]);

    const activeReservations = reservations.filter(
        r => r.status === "Reserved"
    );

    const selectedReservation = activeReservations.find(
        r => r.id === reservationId
    );

    const equipmentName = (id: string) => {
        const equipment = equipmentList.find(
            e => e.id === id
        );

        return equipment
            ? `${equipment.assetTag} - ${equipment.name}`
            : id;
    };

    const studentName = (number: string) => {
        const student = students.find(
            s => s.studentNumber === number
        );

        return student
            ? `${number} - ${student.firstName} ${student.lastName}`
            : number;
    };

    const checkoutEquipment = async () => {
        if (!selectedReservation || busy) return;

        setBusy(true);

        try {
            await celdApi.post("/lending/checkout", {
                reservationId: selectedReservation.id,
                equipmentItemId: selectedReservation.equipmentItemId,
                studentNumber: selectedReservation.studentNumber
            });

            setReservationId("");
        }
        catch {
            alert("Unable to checkout equipment.");
        }
        finally {
            try {
                await loadData();
            }
            catch {
                alert("Unable to refresh lending data.");
            }

            setBusy(false);
        }
    };

    const returnEquipment = async (id: string) => {
        if (busy || !window.confirm("Return this equipment?")) {
            return;
        }

        setBusy(true);

        try {
            await celdApi.post(`/lending/${id}/return`);
        }
        catch {
            alert("Unable to return equipment.");
        }
        finally {
            try {
                await loadData();
            }
            catch {
                alert("Unable to refresh lending data.");
            }

            setBusy(false);
        }
    };

    if (!isStaff) {
        return (
            <div className="container mt-5">
                <div className="alert alert-danger">
                    Access Denied
                </div>
            </div>
        );
    }

    return (
        <div className="container mt-4">
            <h1>Lending Management</h1>

            <div className="card shadow p-3 mb-4">
                <h3>Checkout Equipment</h3>

                <label className="form-label">
                    Select Reservation
                </label>

                <select
                    className="form-select mb-3"
                    value={reservationId}
                    disabled={busy}
                    onChange={e =>
                        setReservationId(e.target.value)
                    }
                >
                    <option value="">
                        Select Active Reservation
                    </option>

                    {activeReservations.map(r => (
                        <option key={r.id} value={r.id}>
                            {equipmentName(r.equipmentItemId)}
                            {" | "}
                            {studentName(r.studentNumber)}
                            {" | "}
                            {new Date(r.reservedFromUtc).toLocaleString()}
                        </option>
                    ))}
                </select>

                {activeReservations.length === 0 && (
                    <div className="alert alert-info">
                        No active reservations available.
                    </div>
                )}

                {selectedReservation && (
                    <div className="alert alert-info">
                        <div>
                            <strong>Equipment: </strong>
                            {equipmentName(
                                selectedReservation.equipmentItemId
                            )}
                        </div>

                        <div>
                            <strong>Student: </strong>
                            {studentName(
                                selectedReservation.studentNumber
                            )}
                        </div>

                        <div>
                            <strong>From: </strong>
                            {new Date(
                                selectedReservation.reservedFromUtc
                            ).toLocaleString()}
                        </div>

                        <div>
                            <strong>Until: </strong>
                            {new Date(
                                selectedReservation.reservedUntilUtc
                            ).toLocaleString()}
                        </div>
                    </div>
                )}

                <button
                    className="btn btn-success"
                    disabled={!selectedReservation || busy}
                    onClick={checkoutEquipment}
                >
                    Checkout Equipment
                </button>
            </div>

            <div className="card shadow">
                <div className="card-body">
                    <h3>Lending Transactions</h3>

                    <div className="table-responsive">
                        <table className="table table-striped table-hover">
                            <thead>
                                <tr>
                                    <th>Student</th>
                                    <th>Equipment</th>
                                    <th>Checked Out</th>
                                    <th>Returned</th>
                                    <th>Status</th>
                                    <th>Actions</th>
                                </tr>
                            </thead>

                            <tbody>
                                {transactions.map(t => (
                                    <tr key={t.id}>
                                        <td>
                                            {studentName(t.studentNumber)}
                                        </td>

                                        <td>
                                            {equipmentName(t.equipmentItemId)}
                                        </td>

                                        <td>
                                            {new Date(
                                                t.checkedOutUtc
                                            ).toLocaleString()}
                                        </td>

                                        <td>
                                            {t.returnedUtc
                                                ? new Date(
                                                    t.returnedUtc
                                                ).toLocaleString()
                                                : "-"}
                                        </td>

                                        <td>
                                            {t.returnedUtc ? (
                                                <span className="badge bg-success">
                                                    Returned
                                                </span>
                                            ) : (
                                                <span className="badge bg-warning text-dark">
                                                    CheckedOut
                                                </span>
                                            )}
                                        </td>

                                        <td>
                                            {!t.returnedUtc && (
                                                <button
                                                    className="btn btn-warning btn-sm"
                                                    disabled={busy}
                                                    onClick={() =>
                                                        returnEquipment(t.id)
                                                    }
                                                >
                                                    Return
                                                </button>
                                            )}
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                </div>
            </div>
        </div>
    );
}
