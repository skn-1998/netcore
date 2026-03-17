import { notFound } from "next/navigation";
import Link from "next/link";
import { fetchDiary, formatDate, type ApiError } from "@/lib/api";
import DeleteButton from "./DeleteButton";

interface Props {
  params: Promise<{ id: string }>;
}

export default async function DiaryDetailPage({ params }: Props) {
  const { id } = await params;

  let diary;
  try {
    diary = await fetchDiary(id);
  } catch (err) {
    if ((err as ApiError).code === "NOT_FOUND") notFound();
    return (
      <div className="alert alert-error">
        日記の取得に失敗しました。
      </div>
    );
  }

  return (
    <>
      <div className="page-header">
        <Link href="/" className="btn btn-secondary">← 一覧へ</Link>
        <div className="page-actions">
          <Link href={`/diaries/${diary.id}/edit`} className="btn btn-secondary">
            ✏️ 編集
          </Link>
          <DeleteButton id={diary.id} />
        </div>
      </div>

      {diary.imageUrl && (
        // eslint-disable-next-line @next/next/no-img-element
        <img
          src={diary.imageUrl}
          alt={diary.title}
          className="diary-image"
        />
      )}

      <h1 className="page-title" style={{ marginBottom: "0.5rem" }}>{diary.title}</h1>
      <p className="diary-meta">
        <time>{formatDate(diary.createdAt)}</time>
      </p>

      <div className="diary-body">{diary.body}</div>
    </>
  );
}
