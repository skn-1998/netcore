import Link from "next/link";
import { fetchDiaries, formatDate, excerpt } from "@/lib/api";

interface Props {
  searchParams: Promise<{ page?: string }>;
}

export default async function DiaryListPage({ searchParams }: Props) {
  const { page: pageStr } = await searchParams;
  const page = Math.max(1, parseInt(pageStr ?? "1", 10));

  let data;
  let error = false;
  try {
    data = await fetchDiaries(page, 12);
  } catch {
    error = true;
  }

  if (error) {
    return (
      <div className="alert alert-error">
        日記の取得に失敗しました。API サーバーが起動しているか確認してください。
      </div>
    );
  }

  const { items = [], totalPages = 1, totalCount = 0 } = data ?? {};

  return (
    <>
      <div className="section-header">
        <h1 className="section-title">日記一覧 <small style={{ fontWeight: 400, color: "var(--fg-muted)", fontSize: "0.8em" }}>({totalCount} 件)</small></h1>
        <Link href="/diaries/new" className="btn btn-primary">
          ＋ 新しい日記
        </Link>
      </div>

      {items.length === 0 ? (
        <div className="empty-state">
          <div className="empty-state-icon">📓</div>
          <p className="empty-state-title">まだ日記がありません</p>
          <p className="empty-state-text">最初の日記を書いてみましょう！</p>
          <Link href="/diaries/new" className="btn btn-primary btn-lg">
            日記を書く
          </Link>
        </div>
      ) : (
        <>
          <div className="diary-grid">
            {items.map((diary) => (
              <Link key={diary.id} href={`/diaries/${diary.id}`} className="diary-card">
                {diary.imageUrl ? (
                  // eslint-disable-next-line @next/next/no-img-element
                  <img
                    src={diary.imageUrl}
                    alt={diary.title}
                    className="diary-card-thumb"
                  />
                ) : (
                  <div className="diary-card-thumb-placeholder">📷</div>
                )}
                <div className="diary-card-body">
                  <h2 className="diary-card-title">{diary.title}</h2>
                  <p className="diary-card-excerpt">{excerpt(diary.body)}</p>
                  <time className="diary-card-date">{formatDate(diary.createdAt)}</time>
                </div>
              </Link>
            ))}
          </div>

          {totalPages > 1 && (
            <nav className="pagination">
              <Link
                href={`/?page=${page - 1}`}
                className={`pagination-link${page <= 1 ? " disabled" : ""}`}
              >
                ← 前へ
              </Link>
              {Array.from({ length: totalPages }, (_, i) => i + 1).map((p) => (
                <Link
                  key={p}
                  href={`/?page=${p}`}
                  className={`pagination-link${p === page ? " active" : ""}`}
                >
                  {p}
                </Link>
              ))}
              <Link
                href={`/?page=${page + 1}`}
                className={`pagination-link${page >= totalPages ? " disabled" : ""}`}
              >
                次へ →
              </Link>
            </nav>
          )}
        </>
      )}
    </>
  );
}
