const API_URL = process.env.NEXT_PUBLIC_API_URL ?? "http://localhost/api";

async function getHello() {
  const res = await fetch(`${API_URL}/weatherforecast`, { cache: "no-store" });
  if (!res.ok) throw new Error("API error");
  return res.json();
}

export default async function Home() {
  let data: unknown = null;
  let error = false;
  try {
    data = await getHello();
  } catch {
    error = true;
  }

  return (
    <main style={{ padding: "2rem", maxWidth: "800px", margin: "0 auto" }}>
      <h1 style={{ marginBottom: "1rem" }}>Next.js + .NET Core + Nginx + PostgreSQL</h1>
      <p style={{ color: "var(--foreground)", opacity: 0.8 }}>
        Docker Compose でクライアント(Next.js)・API(.NET)・Nginx・DB(PostgreSQL) を構成しています。
      </p>
      <section style={{ marginTop: "2rem" }}>
        <h2 style={{ fontSize: "1.125rem", marginBottom: "0.5rem" }}>API 疎通確認</h2>
        {error ? (
          <p style={{ color: "crimson" }}>API に接続できませんでした。api サービスが起動しているか確認してください。</p>
        ) : (
          <pre style={{ background: "#eee", padding: "1rem", borderRadius: "8px", overflow: "auto" }}>
            {JSON.stringify(data, null, 2)}
          </pre>
        )}
      </section>
    </main>
  );
}
