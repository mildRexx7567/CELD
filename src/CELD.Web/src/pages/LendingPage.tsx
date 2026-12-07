import { useAuth } from "../context/AuthContext";
import { useCallback, useEffect, useState } from "react";
import { isAxiosError } from "axios";
import { celdApi } from "../api/celdApi";

type Reservation = {
    id: string;
    equipmentItemId: string;
    studentNumber: string;
    status: string;
    createdAtUtc: string | null;
};

type LendingTransaction = {
    id: string;
    equipmentItemId: string;
    studentNumber: string;
    checkedOutUtc: string;
    returnedUtc: string | null;
    reservationId: string | null;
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

type ReservationEvent = {
    id: string;
    actorUsername: string;
    eventType: string;
    occurredAtUtc: string;
    previousStatus: string | null;
    newStatus: string;
};

function formatDate(value: string | null) {
    return value
        ? new Date(value).toLocaleString()
        : "Unknown (legacy record)";
}

function operationError(error: unknown) {
    if (isAxiosError(error)) {
        switch (error.response?.status) {
            case 400:
                return "Invalid operation.";
            case 401:
                return "Your session has expired.";
            case 403:
                return "You are not authorized.";
            case 404:
                return "The requested record was not found.";
            case 409:
                return "The reservation has changed. Review the refreshed queue.";
        }
    }

    return "Unable to complete the operation. Please try again.";
}

export default function LendingPage() {
    const { user } = useAuth();
    const isStaff = user?.role === "Staff";

    const [pickupQueue, setPickupQueue] =
        useState<Reservation[]>([]);

    const [returnQueue, setReturnQueue] =
        useState<Reservation[]>([]);

    const [transactions, setTransactions] =
        useState<LendingTransaction[]>([]);

    const [equipment, setEquipment] =
        useState<Equipment[]>([]);

    const [students, setStudents] =
        useState<Student[]>([]);

    const [loading, setLoading] = useState(true);
    const [busy, setBusy] = useState(false);
    const [dataError, setDataError] = useState("");
    const [error, setError] = useState("");
    const [success, setSuccess] = useState("");

    const [historyId, setHistoryId] = useState("");
    const [events, setEvents] =
        useState<ReservationEvent[]>([]);

    const [historyLoading, setHistoryLoading] =
        useState(false);

    const [historyError, setHistoryError] =
        useState("");

    const [historyVersion, setHistoryVersion] =
        useState(0);

    const loadData = useCallback(async () => {
        setLoading(true);
        setDataError("");

        try {
            const [pickup, returns, loans, items, people] =
                await Promise.all([
                    celdApi.get("/reservations", {
                        params: { status: "Reserved" }
                    }),
                    celdApi.get("/reservations", {
                        params: { status: "CheckedOut" }
                    }),
                    celdApi.get("/lending"),
                    celdApi.get("/equipment"),
                    celdApi.get("/students")
                ]);

            setPickupQueue(pickup.data);
            setReturnQueue(returns.data);
            setTransactions(loans.data);
            setEquipment(items.data);
            setStudents(people.data);
        } catch {
            setDataError(
                "Unable to load lending data. Use Refresh to retry."
            );
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        if (isStaff) {
            void loadData();
        }
    }, [isStaff, loadData]);

    useEffect(() => {
        if (!historyId || !isStaff) return;

        const controller = new AbortController();

        setHistoryLoading(true);
        setHistoryError("");
        setEvents([]);

        celdApi.get(
            `/reservations/${historyId}/events`,
            { signal: controller.signal }
        )
            .then(response => {
                if (!controller.signal.aborted) {
                    setEvents(response.data);
                }
            })
            .catch(() => {
                if (!controller.signal.aborted) {
                    setHistoryError(
                        "Unable to load reservation history."
                    );
                }
            })
            .finally(() => {
                if (!controller.signal.aborted) {
                    setHistoryLoading(false);
                }
            });

        return () => controller.abort();
    }, [historyId, historyVersion, isStaff]);

    const equipmentName = (id: string) => {
        const item = equipment.find(e => e.id === id);

        return item
            ? `${item.assetTag} - ${item.name}`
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

    const openHistory = (id: string) => {
        setHistoryId(id);
        setHistoryVersion(v => v + 1);
    };

    const checkoutEquipment = async (r: Reservation) => {
        if (!isStaff || busy || loading || dataError) return;

        if (!window.confirm(
            `Checkout ${equipmentName(r.equipmentItemId)} to ${studentName(r.studentNumber)}?`
        )) return;

        setBusy(true);
        setError("");
        setSuccess("");

        try {
            await celdApi.post("/lending/checkout", {
                reservationId: r.id,
                equipmentItemId: r.equipmentItemId,
                studentNumber: r.studentNumber
            });

            setSuccess("Equipment checked out successfully.");
            openHistory(r.id);
        } catch (err) {
            setError(operationError(err));
        } finally {
            await loadData();
            setHistoryVersion(v => v + 1);
            setBusy(false);
        }
    };

    const returnEquipment = async (t: LendingTransaction) => {
        if (!isStaff || busy || loading || dataError) return;

        if (!window.confirm(
            `Return ${equipmentName(t.equipmentItemId)}?`
        )) return;

        setBusy(true);
        setError("");
        setSuccess("");

        try {
            await celdApi.post(`/lending/${t.id}/return`);

            setSuccess("Equipment returned successfully.");

            if (t.reservationId) {
                openHistory(t.reservationId);
            }
        } catch (err) {
            setError(operationError(err));
        } finally {
            await loadData();
            setHistoryVersion(v => v + 1);
            setBusy(false);
        }
    };

    const legacyLoans = transactions.filter(
        t => !t.returnedUtc && !t.reservationId
    );

    const completedLoans = transactions.filter(
        t => t.returnedUtc !== null
    );

    if (!isStaff) {
        return (
            <main className="container mt-4">
                <div className="alert alert-danger" role="alert">
                    Access denied.
                </div>
            </main>
        );
    }

    return (
        <main className="container py-4">
            <h1>Lending Management</h1>

            <p className="text-muted">
                Manage equipment pickups, returns and lending history.
            </p>

            <button
                className="btn btn-outline-primary mb-3"
                disabled={loading || busy}
                onClick={() => {
                    void loadData();
                    setHistoryVersion(v => v + 1);
                }}
            >
                Refresh
            </button>

            {loading && (
                <div className="alert alert-info" role="status">
                    Loading lending data...
                </div>
            )}

            {busy && (
                <p role="status">Processing operation...</p>
            )}

            {dataError && (
                <div className="alert alert-danger" role="alert">
                    {dataError}
                </div>
            )}

            {error && (
                <div className="alert alert-danger" role="alert">
                    {error}
                </div>
            )}

            {success && (
                <div className="alert alert-success" role="status">
                    {success}
                </div>
            )}

            {!loading && !dataError && (
                <>
                    <section className="card shadow-sm mb-4">
                        <div className="card-body">
                            <h2 className="h4">
                                Pickup Queue ({pickupQueue.length})
                            </h2>

                            <p className="text-muted">
                                Reservations awaiting pickup.
                            </p>

                            {pickupQueue.length === 0 ? (
                                <p>No reservations awaiting pickup.</p>
                            ) : (
                                <div className="table-responsive">
                                    <table className="table table-striped">
                                        <thead>
                                            <tr>
                                                <th>Equipment</th>
                                                <th>Student</th>
                                                <th>Created at</th>
                                                <th>Status</th>
                                                <th>Actions</th>
                                            </tr>
                                        </thead>

                                        <tbody>
                                            {pickupQueue.map(r => (
                                                <tr key={r.id}>
                                                    <td>{equipmentName(r.equipmentItemId)}</td>
                                                    <td>{studentName(r.studentNumber)}</td>
                                                    <td>{formatDate(r.createdAtUtc)}</td>
                                                    <td>
                                                        <span className="badge bg-primary">
                                                            Reserved
                                                        </span>
                                                    </td>
                                                    <td>
                                                        <button
                                                            className="btn btn-success btn-sm me-2 mb-1"
                                                            disabled={busy}
                                                            onClick={() => void checkoutEquipment(r)}
                                                        >
                                                            Checkout
                                                        </button>

                                                        <button
                                                            className="btn btn-outline-primary btn-sm mb-1"
                                                            onClick={() => openHistory(r.id)}
                                                        >
                                                            View history
                                                        </button>
                                                    </td>
                                                </tr>
                                            ))}
                                        </tbody>
                                    </table>
                                </div>
                            )}
                        </div>
                    </section>

                    <section className="card shadow-sm mb-4">
                        <div className="card-body">
                            <h2 className="h4">
                                Return Queue ({returnQueue.length})
                            </h2>

                            <p className="text-muted">
                                Equipment currently checked out.
                            </p>

                            {returnQueue.length === 0 ? (
                                <p>No reservations awaiting return.</p>
                            ) : (
                                <div className="table-responsive">
                                    <table className="table table-striped">
                                        <thead>
                                            <tr>
                                                <th>Equipment</th>
                                                <th>Student</th>
                                                <th>Created at</th>
                                                <th>Checked out at</th>
                                                <th>Status</th>
                                                <th>Actions</th>
                                            </tr>
                                        </thead>

                                        <tbody>
                                            {returnQueue.map(r => {
                                                const loan = transactions.find(
                                                    t => t.reservationId === r.id &&
                                                        !t.returnedUtc
                                                );

                                                return (
                                                    <tr key={r.id}>
                                                        <td>{equipmentName(r.equipmentItemId)}</td>
                                                        <td>{studentName(r.studentNumber)}</td>
                                                        <td>{formatDate(r.createdAtUtc)}</td>
                                                        <td>{loan ? formatDate(loan.checkedOutUtc) : "Not found"}</td>
                                                        <td>
                                                            <span className="badge bg-warning text-dark">
                                                                CheckedOut
                                                            </span>
                                                        </td>
                                                        <td>
                                                            <button
                                                                className="btn btn-warning btn-sm me-2 mb-1"
                                                                disabled={busy || !loan}
                                                                onClick={() => {
                                                                    if (loan) void returnEquipment(loan);
                                                                }}
                                                            >
                                                                Return
                                                            </button>

                                                            <button
                                                                className="btn btn-outline-primary btn-sm mb-1"
                                                                onClick={() => openHistory(r.id)}
                                                            >
                                                                View history
                                                            </button>

                                                            {!loan && (
                                                                <p className="text-danger small">
                                                                    Active loan not found. Refresh the queue.
                                                                </p>
                                                            )}
                                                        </td>
                                                    </tr>
                                                );
                                            })}
                                        </tbody>
                                    </table>
                                </div>
                            )}
                        </div>
                    </section>

                    {legacyLoans.length > 0 && (
                        <section className="card shadow-sm mb-4">
                            <div className="card-body">
                                <h2 className="h4">Legacy Active Loans</h2>

                                <p>
                                    Older loans without linked reservations.
                                </p>

                                {legacyLoans.map(t => (
                                    <div
                                        key={t.id}
                                        className="border rounded p-3 mb-2"
                                    >
                                        <p>{equipmentName(t.equipmentItemId)}</p>
                                        <p>{studentName(t.studentNumber)}</p>
                                        <p>Checked out: {formatDate(t.checkedOutUtc)}</p>

                                        <button
                                            className="btn btn-warning btn-sm"
                                            disabled={busy}
                                            onClick={() => void returnEquipment(t)}
                                        >
                                            Return legacy loan
                                        </button>
                                    </div>
                                ))}
                            </div>
                        </section>
                    )}

                    <section className="card shadow-sm mb-4">
                        <div className="card-body">
                            <h2 className="h4">
                                Lending History ({completedLoans.length})
                            </h2>

                            {completedLoans.length === 0 ? (
                                <p>No completed loans.</p>
                            ) : (
                                <div className="table-responsive">
                                    <table className="table table-striped">
                                        <thead>
                                            <tr>
                                                <th>Equipment</th>
                                                <th>Student</th>
                                                <th>Checked out</th>
                                                <th>Returned</th>
                                                <th>Status</th>
                                                <th>History</th>
                                            </tr>
                                        </thead>

                                        <tbody>
                                            {completedLoans.map(t => (
                                                <tr key={t.id}>
                                                    <td>{equipmentName(t.equipmentItemId)}</td>
                                                    <td>{studentName(t.studentNumber)}</td>
                                                    <td>{formatDate(t.checkedOutUtc)}</td>
                                                    <td>{formatDate(t.returnedUtc)}</td>
                                                    <td>
                                                        <span className="badge bg-success">
                                                            Returned
                                                        </span>
                                                    </td>
                                                    <td>
                                                        {t.reservationId ? (
                                                            <button
                                                                className="btn btn-outline-primary btn-sm"
                                                                onClick={() => openHistory(t.reservationId!)}
                                                            >
                                                                View history
                                                            </button>
                                                        ) : (
                                                            "Legacy record"
                                                        )}
                                                    </td>
                                                </tr>
                                            ))}
                                        </tbody>
                                    </table>
                                </div>
                            )}
                        </div>
                    </section>
                </>
            )}

            {historyId && (
                <section
                    className="card shadow-sm mb-4"
                    aria-labelledby="eventHistoryHeading"
                >
                    <div className="card-body">
                        <h2 id="eventHistoryHeading" className="h4">
                            Reservation Event History
                        </h2>

                        <p className="text-muted">
                            Reservation: {historyId}
                        </p>

                        <button
                            className="btn btn-outline-secondary btn-sm mb-3"
                            onClick={() => setHistoryId("")}
                        >
                            Close history
                        </button>

                        {historyLoading ? (
                            <p role="status">Loading history...</p>
                        ) : historyError ? (
                            <div className="alert alert-danger" role="alert">
                                {historyError}
                            </div>
                        ) : events.length === 0 ? (
                            <p>No recorded events for this reservation.</p>
                        ) : (
                            <div className="table-responsive">
                                <table className="table table-striped">
                                    <thead>
                                        <tr>
                                            <th>Event</th>
                                            <th>Actor</th>
                                            <th>Date and time</th>
                                            <th>Previous status</th>
                                            <th>New status</th>
                                        </tr>
                                    </thead>

                                    <tbody>
                                        {events.map(event => (
                                            <tr key={event.id}>
                                                <td>{event.eventType}</td>
                                                <td>{event.actorUsername}</td>
                                                <td>{formatDate(event.occurredAtUtc)}</td>
                                                <td>{event.previousStatus ?? "-"}</td>
                                                <td>{event.newStatus}</td>
                                            </tr>
                                        ))}
                                    </tbody>
                                </table>
                            </div>
                        )}
                    </div>
                </section>
            )}
        </main>
    );
}
