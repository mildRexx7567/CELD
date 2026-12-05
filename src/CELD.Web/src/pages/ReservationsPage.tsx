import { useAuth } from "../context/AuthContext";
import { useEffect, useState } from "react";
import { celdApi } from "../api/celdApi";

type Reservation = {
    id: string;
    equipmentItemId: string;
    studentNumber: string;
    reservedFromUtc: string;
    reservedUntilUtc: string;
    status: string;
    createdAtUtc: string | null;
};

type ReservationEvent = {
    id: string;
    reservationId: string;
    actorUserId: string;
    actorUsername: string;
    eventType: string;
    occurredAtUtc: string;
    previousStatus: string | null;
    newStatus: string;
};

type Equipment = {
    id: string;
    assetTag: string;
    name: string;
};

export default function ReservationsPage() {
    const { user } = useAuth();

    const isStaff = user?.role === "Staff";
    const isStudent = user?.role === "Student";

    const [reservations, setReservations] =
        useState<Reservation[]>([]);

    const [equipmentList, setEquipmentList] =
        useState<Equipment[]>([]);

    const [availableIds, setAvailableIds] =
        useState<string[]>([]);

    const availableEquipment = equipmentList.filter(
        e => availableIds.includes(e.id)
    );

    const [equipmentItemId, setEquipmentItemId] =
        useState("");

    const [reservedFromUtc, setReservedFromUtc] =
        useState("");

    const [reservedUntilUtc, setReservedUntilUtc] =
        useState("");

    const [loading, setLoading] = useState(true);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState("");
    const [success, setSuccess] = useState("");

    const [statusFilter, setStatusFilter] = useState("");
    const [historyId, setHistoryId] = useState("");
    const [events, setEvents] = useState<ReservationEvent[]>([]);
    const [historyLoading, setHistoryLoading] = useState(false);
    const [historyError, setHistoryError] = useState("");
    const [historyVersion, setHistoryVersion] = useState(0);

    const loadAvailability = async () => {
        const response = await celdApi.get(
            "/equipment/availability"
        );

        const ids = response.data
            .filter((item: {
                equipmentItemId: string;
                isAvailable: boolean;
            }) => item.isAvailable === true)
            .map((item: {
                equipmentItemId: string;
            }) => item.equipmentItemId);

        setAvailableIds(ids);

        setEquipmentItemId(current =>
            ids.includes(current) ? current : ""
        );
    };

    const loadReservations = async () => {
        const response = await celdApi.get("/reservations", { params: { status: statusFilter || undefined } });
        setReservations(response.data);
    };

    useEffect(() => {
        let active = true;
        setLoading(true);
        setError("");
        const load = async () => {
            try {
                const [reservationResponse, equipmentResponse, availabilityResponse] =
                    await Promise.all([
                        celdApi.get("/reservations", { params: { status: statusFilter || undefined } }),
                        celdApi.get("/equipment"),
                        celdApi.get("/equipment/availability")
                    ]);

                if (!active) return;
                setReservations(reservationResponse.data);
                setEquipmentList(equipmentResponse.data);

                const ids = availabilityResponse.data
                    .filter((item: {
                        equipmentItemId: string;
                        isAvailable: boolean;
                    }) => item.isAvailable === true)
                    .map((item: {
                        equipmentItemId: string;
                    }) => item.equipmentItemId);

                setAvailableIds(ids);

                setEquipmentItemId(current =>
                    ids.includes(current) ? current : ""
                );
            }
            catch {
                if (active) setError("Unable to load reservations.");
            }
            finally {
                if (active) setLoading(false);
            }
        };

        void load();
        return () => { active = false; };
    }, [statusFilter]);

    useEffect(() => {
        if (!historyId) return;

        const controller = new AbortController();

        setHistoryLoading(true);
        setHistoryError("");
        setEvents([]);

        celdApi.get(`/reservations/${historyId}/events`, {
            signal: controller.signal
        })
            .then(response => {
                if (!controller.signal.aborted)
                    setEvents(response.data);
            })
            .catch(() => {
                if (!controller.signal.aborted)
                    setHistoryError("Unable to load reservation history.");
            })
            .finally(() => {
                if (!controller.signal.aborted)
                    setHistoryLoading(false);
            });

        return () => controller.abort();
    }, [historyId, historyVersion]);

    const createReservation = async () => {
        if (!isStudent || busy) return;

        setError("");
        setSuccess("");

        if (!availableIds.includes(equipmentItemId) ||
            !reservedFromUtc ||
            !reservedUntilUtc) {
            setError("Complete all required fields.");
            return;
        }

        if (new Date(reservedFromUtc) >=
            new Date(reservedUntilUtc)) {
            setError("End date must be after start date.");
            return;
        }

        setBusy(true);

        try {
            await celdApi.post("/reservations", {
                equipmentItemId,
                studentNumber: user.studentNumber,
                reservedFromUtc:
                    new Date(reservedFromUtc).toISOString(),
                reservedUntilUtc:
                    new Date(reservedUntilUtc).toISOString()
            });

            setEquipmentItemId("");
            setReservedFromUtc("");
            setReservedUntilUtc("");
            setSuccess("Reservation created successfully.");
        }
        catch {
            setError("Unable to create reservation.");
        }
        finally {
            try {
                await Promise.all([loadReservations(), loadAvailability()]);
                setHistoryVersion(v => v + 1);
            }
            catch {
                setError("Unable to refresh reservations.");
            }

            setBusy(false);
        }
    };

    const cancelReservation = async (id: string) => {
        if (!isStudent || busy) return;

        const reservation = reservations.find(r => r.id === id);

        if (!reservation ||
            reservation.studentNumber !== user.studentNumber ||
            reservation.status !== "Reserved") {
            return;
        }

        if (!window.confirm("Cancel this reservation?")) {
            return;
        }

        setBusy(true);
        setError("");
        setSuccess("");

        try {
            await celdApi.delete(`/reservations/${id}`);
            setSuccess("Reservation cancelled successfully.");
        }
        catch {
            setError("Unable to cancel reservation.");
        }
        finally {
            try {
                await Promise.all([loadReservations(), loadAvailability()]);
                setHistoryVersion(v => v + 1);
            }
            catch {
                setError("Unable to refresh reservations.");
            }

            setBusy(false);
        }
    };

    const equipmentName = (equipmentId: string) => {
        const equipment = equipmentList.find(
            e => e.id === equipmentId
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

            {isStudent && (
                <div className="card shadow p-3 mb-4">
                    <h3>Create Reservation</h3>

                    {!loading && availableEquipment.length === 0 && (
                        <div className="alert alert-warning" role="status">
                            No equipment is currently available.
                        </div>
                    )}

                    <div className="alert alert-info">
                        You may create your own reservations
                        and cancel them before pickup.
                    </div>

                    <label
                        htmlFor="equipment"
                        className="form-label"
                    >
                        Equipment
                    </label>

                    <select
                        id="equipment"
                        disabled={busy || loading || availableEquipment.length === 0}
                        className="form-select mb-3"
                        value={equipmentItemId}
                        onChange={e =>
                            setEquipmentItemId(e.target.value)
                        }
                    >
                        <option value="">Select Available Equipment</option>

                        {availableEquipment.map(equipment => (
                            <option
                                key={equipment.id}
                                value={equipment.id}
                            >
                                {equipment.assetTag} - {equipment.name}
                            </option>
                        ))}
                    </select>

                    <label
                        htmlFor="studentNumber"
                        className="form-label"
                    >
                        Student Number
                    </label>

                    <input
                        id="studentNumber"
                        className="form-control mb-3"
                        value={user?.studentNumber ?? ""}
                        readOnly
                    />

                    <label
                        htmlFor="reservedFrom"
                        className="form-label"
                    >
                        Reservation Start
                    </label>

                    <input
                        id="reservedFrom"
                        type="datetime-local"
                        className="form-control mb-3"
                        value={reservedFromUtc}
                        onChange={e =>
                            setReservedFromUtc(e.target.value)
                        }
                    />

                    <label
                        htmlFor="reservedUntil"
                        className="form-label"
                    >
                        Reservation End
                    </label>

                    <input
                        id="reservedUntil"
                        type="datetime-local"
                        className="form-control mb-3"
                        value={reservedUntilUtc}
                        onChange={e =>
                            setReservedUntilUtc(e.target.value)
                        }
                    />

                    <button
                        className="btn btn-success"
                        onClick={createReservation}
                        disabled={busy || loading || !availableIds.includes(equipmentItemId)}
                    >
                        {busy ? "Processing..." : "Create Reservation"}
                    </button>
                </div>
            )}

            <div className="card shadow">
                <div className="card-body">
                    <h3>Reservation History</h3>
                    <label htmlFor="statusFilter" className="form-label">
                        Filter by status
                    </label>

                    <select
                        id="statusFilter"
                        className="form-select mb-3"
                        value={statusFilter}
                        disabled={busy}
                        onChange={e => {
                            setHistoryId("");
                            setStatusFilter(e.target.value);
                        }}
                    >
                        <option value="">All statuses</option>
                        <option value="Reserved">Reserved</option>
                        <option value="CheckedOut">Checked Out</option>
                        <option value="Returned">Returned</option>
                        <option value="Cancelled">Cancelled</option>
                    </select>


                    {loading ? (
                        <p role="status">Loading reservations...</p>
                    ) : reservations.length === 0 ? (
                        <p>No reservations to display.</p>
                    ) : (
                        <div className="table-responsive">
                            <table className="table table-striped table-hover">
                                <thead>
                                    <tr>
                                        <th>Student</th>
                                        <th>Equipment</th>
                                        <th>Created at</th>
                                        <th>From</th>
                                        <th>Until</th>
                                        <th>Status</th>
                                        <th>History</th>{isStudent && <th>Actions</th>}
                                    </tr>
                                </thead>

                                <tbody>
                                    {reservations.map(r => (
                                        <tr key={r.id}>
                                            <td>{r.studentNumber}</td>
                                            <td>
                                                {equipmentName(r.equipmentItemId)}
                                            </td>                                            <td>
                                                {r.createdAtUtc
                                                    ? new Date(r.createdAtUtc).toLocaleString()
                                                    : "Unknown (legacy record)"}
                                            </td>
                                            <td>
                                                {new Date(r.reservedFromUtc)
                                                    .toLocaleString()}
                                            </td>
                                            <td>
                                                {new Date(r.reservedUntilUtc)
                                                    .toLocaleString()}
                                            </td>
                                            <td>
                                                <span className={`badge ${
                                                    r.status === "Reserved"
                                                        ? "bg-primary"
                                                        : r.status === "CheckedOut"
                                                        ? "bg-warning text-dark"
                                                        : r.status === "Returned"
                                                        ? "bg-success"
                                                        : r.status === "Cancelled"
                                                        ? "bg-danger"
                                                        : "bg-secondary"
                                                }`}>
                                                    {r.status}
                                                </span>
                                            </td>

                                            <td>
                                                <button
                                                    className="btn btn-outline-primary btn-sm"
                                                    aria-expanded={historyId === r.id}
                                                    aria-controls="reservationEvents"
                                                    onClick={() => {
                                                        setEvents([]);
                                                        setHistoryError("");
                                                        setHistoryLoading(true);
                                                        setHistoryId(
                                                            historyId === r.id ? "" : r.id
                                                        );
                                                    }}
                                                >
                                                    {historyId === r.id
                                                        ? "Hide history"
                                                        : "View history"}
                                                </button>
                                            </td>

                                            {isStudent && (
                                                <td>
                                                    {r.studentNumber ===
                                                        user.studentNumber &&
                                                        r.status === "Reserved" && (
                                                        <button
                                                            className="btn btn-danger btn-sm"
                                                            disabled={busy}
                                                            onClick={() =>
                                                                cancelReservation(r.id)
                                                            }
                                                        >
                                                            Cancel
                                                        </button>
                                                    )}
                                                </td>
                                            )}
                                        </tr>
                                    ))}
                                </tbody>
                            </table>
                        </div>
                    )}
                </div>
            </div>
            <section
                id="reservationEvents"
                className="card shadow mt-4 mb-4"
                aria-labelledby="historyHeading"
                hidden={!historyId}
            >
                <div className="card-body">
                    <h3 id="historyHeading">Reservation Event History</h3>

                    <p>Reservation: {historyId}</p>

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
                                            <td>
                                                {new Date(event.occurredAtUtc)
                                                    .toLocaleString()}
                                            </td>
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

        </div>
    );
}
