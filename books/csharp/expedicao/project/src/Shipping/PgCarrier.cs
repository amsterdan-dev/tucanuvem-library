using Npgsql;

namespace Shipping;

public sealed class PgCarrier(NpgsqlDataSource db) : ICarrier
{
    public Label Issue(Guid key, Parcel parcel)
    {
        using var cmd = db.CreateCommand("""
            INSERT INTO labels AS l (request, shipment, grams) VALUES ($1, $2, $3)
            ON CONFLICT (request) DO UPDATE SET request = excluded.request
            WHERE l.shipment = excluded.shipment AND l.grams = excluded.grams
            RETURNING number
            """);
        cmd.Parameters.AddWithValue(key);
        cmd.Parameters.AddWithValue(parcel.Shipment);
        cmd.Parameters.AddWithValue(parcel.Grams);
        if (cmd.ExecuteScalar() is not int number) throw new KeyConflict();
        return new Label(parcel.Shipment, parcel.Grams, number);
    }
}
