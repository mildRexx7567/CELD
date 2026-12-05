import { useEffect, useState } from "react";
import { celdApi } from "../api/celdApi";
import { Link } from "react-router-dom";

type Equipment = {
    id: string;
    assetTag: string;
    name: string;
    categoryId: string;
    description: string;
    isAvailable?: boolean;
};

const categories: Record<string, string> = {
    "11111111-1111-1111-1111-111111111111": "Laptop",
    "22222222-2222-2222-2222-222222222222": "Camera"
};

export default function CatalogPage() {
    const [equipment, setEquipment] = useState<Equipment[]>([]);
    const [search, setSearch] = useState("");
    const [category, setCategory] = useState("");
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    const loadEquipment = async () => {
        setLoading(true);
        setError("");

        try {
            const [catalog, availability] = await Promise.all([
                celdApi.get("/equipment", {
                    params: {
                        name: search.trim() || undefined,
                        categoryId: category || undefined
                    }
                }),
                celdApi.get("/equipment/availability")
            ]);

            const availabilityMap = new Map<string, boolean>(
                availability.data.map(
                    (item: {
                        equipmentItemId: string;
                        isAvailable: boolean;
                    }) => [
                        item.equipmentItemId,
                        item.isAvailable
                    ]
                )
            );

            setEquipment(
                catalog.data.map((item: Equipment) => ({
                    ...item,
                    isAvailable: availabilityMap.get(item.id)
                }))
            );
        } catch {
            setEquipment([]);
            setError("Unable to load the equipment catalog. Please try again.");
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        const timer = window.setTimeout(() => {
            void loadEquipment();
        }, 300);

        return () => window.clearTimeout(timer);
    }, [search, category]);

    const filteredEquipment = equipment;

    return (
        <main className="container py-4">

            <div className="mb-4">
                <h1>Equipment Catalog</h1>
                <p className="text-muted">
                    Browse campus equipment without signing in.
                </p>
            </div>

            <div className="card shadow-sm mb-4">
                <div className="card-body">
                    <div className="row g-3 align-items-end">

                        <div className="col-md-6">
                            <label
                                htmlFor="catalog-search"
                                className="form-label"
                            >
                                Search by name
                            </label>

                            <input
                                id="catalog-search"
                                className="form-control"
                                placeholder="Search equipment..."
                                value={search}
                                onChange={e =>
                                    setSearch(e.target.value)
                                }
                            />
                        </div>

                        <div className="col-md-4">
                            <label
                                htmlFor="catalog-category"
                                className="form-label"
                            >
                                Category
                            </label>

                            <select
                                id="catalog-category"
                                className="form-select"
                                value={category}
                                onChange={e =>
                                    setCategory(e.target.value)
                                }
                            >
                                <option value="">
                                    All categories
                                </option>

                                {Object.entries(categories).map(
                                    ([id, name]) => (
                                        <option key={id} value={id}>
                                            {name}
                                        </option>
                                    )
                                )}
                            </select>
                        </div>

                        <div className="col-md-2">
                            <button
                                className="btn btn-outline-primary w-100"
                                onClick={loadEquipment}
                                disabled={loading}
                            >
                                Refresh
                            </button>
                        </div>

                    </div>
                </div>
            </div>

            {loading && (
                <div className="alert alert-info" role="status">
                    Loading equipment...
                </div>
            )}

            {error && (
                <div className="alert alert-danger" role="alert">
                    {error}
                </div>
            )}

            {!loading && !error && (
                <>
                    <p className="text-muted" role="status">
                        {filteredEquipment.length} equipment item(s) found.
                    </p>

                    {filteredEquipment.length === 0 ? (
                        <div className="alert alert-secondary">
                            No equipment matches your search.
                        </div>
                    ) : (
                        <div className="row g-3">

                            {filteredEquipment.map(item => (
                                <div
                                    key={item.id}
                                    className="col-md-6 col-lg-4"
                                >
                                    <article className="card shadow-sm h-100">
                                        <div className="card-body">

                                            <span className="badge bg-secondary mb-2">
                                                {categories[item.categoryId]
                                                    ?? "Other"}
                                            </span>

                                            <div className="mb-2">
    <span className={
        item.isAvailable === true
            ? "badge bg-success"
            : item.isAvailable === false
                ? "badge bg-danger"
                : "badge bg-secondary"
    }>
        {item.isAvailable === true
            ? "Available"
            : item.isAvailable === false
                ? "Unavailable"
                : "Availability unknown"}
    </span>
</div>

<h2 className="h5">
                                                {item.name}
                                            </h2>

                                            <p className="mb-2">
    {item.description || "Description not available."}
</p>

<p className="text-muted mb-0">
                                                Asset code: {item.assetTag}
                                            </p>

<Link
    to={`/catalog/${item.id}`}
    className="btn btn-outline-primary w-100 mt-3"
    aria-label={`View details for ${item.name}`}
>
    View details
</Link>

                                        </div>
                                    </article>
                                </div>
                            ))}

                        </div>
                    )}
                </>
            )}

        </main>
    );
}




