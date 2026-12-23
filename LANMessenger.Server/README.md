# LANMessenger.Server setup

The server requires a JWT signing secret in configuration before it starts. Configure it through a secret store or environment variables; do not commit signing keys or bootstrap passwords to source control.

Required configuration:

- `Jwt__SigningKey`: random secret material of at least 32 bytes.
- `BootstrapAdmin__Username`: initial administrator username (3-32 letters, digits, periods, underscores, or hyphens).
- `BootstrapAdmin__Password`: initial administrator password (16-128 characters).
- `BootstrapAdmin__DisplayName`: optional display name for the initial administrator.

The bootstrap administrator is created only when the database contains no users. Startup fails if the database is empty and bootstrap credentials are missing, so public registration cannot claim the first-account setup. The registration API always assigns the `User` role and does not accept a role field. Once the first user exists, changing bootstrap configuration will not create or promote another administrator.

The server applies EF Core migrations at startup. The SQLite database defaults to `LANMessenger.db`; it can be overridden with `ConnectionStrings__Default`, for example when running isolated development or test instances. The listening address defaults to `http://0.0.0.0:5000` and can be overridden with `Urls`. This default HTTP endpoint is for local development only; configure HTTPS or a trusted TLS-terminating reverse proxy before sending passwords or bearer tokens across a network. Update the client's `ServerBaseUrl` to match the deployed endpoint.

JWT tokens expire after 60 minutes by default. `Jwt__Issuer`, `Jwt__Audience`, and `Jwt__AccessTokenMinutes` can optionally override their defaults; token lifetime must remain between 5 and 1440 minutes.

Authenticated clients can list other active users through `GET /api/users`. The chat hub supports public broadcasts and private delivery to a selected user; private messages are delivered only to the sender's and recipient's active SignalR connections and are not persisted.
