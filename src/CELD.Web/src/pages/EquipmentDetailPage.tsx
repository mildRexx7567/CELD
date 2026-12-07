import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { isAxiosError } from "axios";
import { celdApi } from "../api/celdApi";

type Equipment = {
    id: string;
    assetTag: string;
    name: string;
    categoryId: string;
    description: string;
};

type Availability = {
    equipmentItemId: string;
    isAvailable: boolean;
};

const categories: Record<string, string> = {
    "11111111-1111-1111-1111-111111111111": "Laptop",
    "22222222-2222-2222-2222-222222222222": "Camera"
};

export default function EquipmentDetailPage() {
    const { id } = useParams<{ id: string }>();

    const [equipment, setEquipment] =
        useState<Equipment | null>(null);

    const [available, setAvailable] =
        useState<boolean | undefined>(undefined);

    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    useEffect(() => {
        const controller = new AbortController();

        const loadDetails = async () => {
            setLoading(true);
            setError("");
            setEquipment(null);
            setAvailable(undefined);

            try {
                const [detail, availability] = await Promise.all([
                    celdApi.get<Equipment>(`/equipment/${id}`, {
                        signal: controller.signal
                    }),
                    celdApi.get<Availability[]>("/equipment/availability", {
                        signal: controller.signal
                    })
                ]);

                if (controller.signal.aborted) return;

                setEquipment(detail.data);

                setAvailable(
                    availability.data.find(
                        item => item.equipmentItemId === detail.data.id
                    )?.isAvailable
                );
            } catch (err) {
                if (controller.signal.aborted) return;

                if (isAxiosError(err) && err.response?.status === 404) {
                    setError("Equipment not found.");
                } else {
                    setError("Unable to load equipment details. Please try again.");
                }
            } finally {
                if (!controller.signal.aborted) {
                    setLoading(false);
                }
            }
        };

        void loadDetails();

        return () => controller.abort();
    }, [id]);

    return (
        <main className="container py-4">

            <Link
                to="/catalog"
                className="btn btn-outline-secondary mb-4"
            >
                Back to catalog
            </Link>

            <h1 className="mb-4">Equipment Details</h1>

            {loading && (
                <div className="alert alert-info" role="status">
                    Loading equipment details...
                </div>
            )}

            {error && (
                <div className="alert alert-danger" role="alert">
                    {error}
                </div>
            )}

            {!loading && !error && equipment && (
                <article className="card shadow-sm">
                    <div className="card-body p-4">

                        <h2>{equipment.name}</h2>

                        <hr />

                        <dl>
                            <dt>Asset code</dt>
                            <dd>{equipment.assetTag}</dd>

                            <dt>Category</dt>
                            <dd>
                                {categories[equipment.categoryId] ?? "Other"}
                            </dd>

                            <dt>Description</dt>
                            <dd>
                                {equipment.description ||
                                    "Description not available."}
                            </dd>

                            <dt>Current availability</dt>
                            <dd>
                                <span className={
                                    available === true
                                        ? "badge bg-success"
                                        : available === false
                                            ? "badge bg-danger"
                                            : "badge bg-secondary"
                                }>
                                    {available === true
                                        ? "Available"
                                        : available === false
                                            ? "Unavailable"
                                            : "Availability unknown"}
                                </span>
                            </dd>
                        </dl>

                    </div>
                </article>
            )}

        </main>
    );
}
