"use client";

import { useEffect, useRef, useState } from "react";
import { useRouter, useParams } from "next/navigation";
import Link from "next/link";
import { fetchDiary, updateDiary, type Diary, type ApiError } from "@/lib/api";

export default function EditDiaryPage() {
  const { id } = useParams<{ id: string }>();
  const router  = useRouter();
  const fileRef = useRef<HTMLInputElement>(null);

  const [diary, setDiary]     = useState<Diary | null>(null);
  const [loading, setLoading] = useState(true);
  const [preview, setPreview] = useState<string | null>(null);
  const [fileName, setFileName] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [errors, setErrors]   = useState<Record<string, string>>({});
  const [apiError, setApiError] = useState<string | null>(null);

  useEffect(() => {
    fetchDiary(id)
      .then((d) => { setDiary(d); setLoading(false); })
      .catch(() => { router.push("/"); });
  }, [id, router]);

  function handleFileChange(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    if (!file) return;
    setFileName(file.name);
    setPreview(URL.createObjectURL(file));
  }

  function validate(data: FormData): Record<string, string> {
    const errs: Record<string, string> = {};
    if (!String(data.get("title") ?? "").trim()) errs.title = "タイトルを入力してください。";
    else if (String(data.get("title")).length > 200) errs.title = "タイトルは 200 文字以内で入力してください。";
    if (!String(data.get("body") ?? "").trim()) errs.body = "本文を入力してください。";
    const image = data.get("image") as File | null;
    if (image && image.size > 0 && !image.type.startsWith("image/")) {
      errs.image = "画像ファイルを選択してください。";
    }
    return errs;
  }

  async function handleSubmit(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = new FormData(e.currentTarget);
    const errs = validate(form);
    if (Object.keys(errs).length > 0) { setErrors(errs); return; }

    setErrors({});
    setApiError(null);
    setSubmitting(true);

    try {
      await updateDiary(id, form);
      router.push(`/diaries/${id}`);
      router.refresh();
    } catch (err) {
      const apiErr = err as ApiError;
      if (apiErr.details) {
        const mapped: Record<string, string> = {};
        for (const [k, msgs] of Object.entries(apiErr.details)) {
          mapped[k] = msgs[0] ?? "";
        }
        setErrors(mapped);
      } else {
        setApiError(apiErr.message ?? "更新に失敗しました。");
      }
    } finally {
      setSubmitting(false);
    }
  }

  if (loading) return <div className="spinner" />;
  if (!diary)  return null;

  return (
    <>
      <div className="page-header">
        <h1 className="page-title">日記を編集する</h1>
        <Link href={`/diaries/${id}`} className="btn btn-secondary">← 詳細へ戻る</Link>
      </div>

      {apiError && <div className="alert alert-error">{apiError}</div>}

      <form onSubmit={handleSubmit} className="form-card">
        {/* タイトル */}
        <div className="form-row">
          <label className="form-label" htmlFor="title">
            タイトル <span style={{ color: "var(--danger)" }}>*</span>
          </label>
          <input
            id="title"
            name="title"
            type="text"
            maxLength={200}
            defaultValue={diary.title}
            className="form-input"
          />
          {errors.title && <p className="form-error">{errors.title}</p>}
        </div>

        {/* 本文 */}
        <div className="form-row">
          <label className="form-label" htmlFor="body">
            本文 <span style={{ color: "var(--danger)" }}>*</span>
          </label>
          <textarea
            id="body"
            name="body"
            defaultValue={diary.body}
            className="form-textarea"
            rows={7}
          />
          {errors.body && <p className="form-error">{errors.body}</p>}
        </div>

        {/* 画像 */}
        <div className="form-row">
          <span className="form-label">画像（差し替える場合のみ選択）</span>
          {!preview && diary.imageUrl && (
            <>
              <p style={{ fontSize: "0.8125rem", color: "var(--fg-muted)", marginBottom: "0.5rem" }}>
                現在の画像:
              </p>
              {/* eslint-disable-next-line @next/next/no-img-element */}
              <img src={diary.imageUrl} alt="現在の画像" className="form-preview" style={{ marginBottom: "0.75rem" }} />
            </>
          )}
          <label className="form-file-label" htmlFor="image">
            <span style={{ fontSize: "1.75rem" }}>🖼️</span>
            <span>クリックして新しい画像を選択</span>
            <span style={{ fontSize: "0.75rem" }}>JPEG / PNG（最大 5MB）</span>
            {fileName && (
              <span style={{ color: "var(--accent)", fontWeight: 600 }}>{fileName}</span>
            )}
          </label>
          <input
            id="image"
            name="image"
            type="file"
            accept="image/jpeg,image/png,image/webp"
            className="form-file-input"
            ref={fileRef}
            onChange={handleFileChange}
          />
          {preview && (
            // eslint-disable-next-line @next/next/no-img-element
            <img src={preview} alt="新しい画像プレビュー" className="form-preview" />
          )}
          {errors.image && <p className="form-error">{errors.image}</p>}
        </div>

        <div className="form-actions">
          <Link href={`/diaries/${id}`} className="btn btn-secondary">キャンセル</Link>
          <button type="submit" className="btn btn-primary btn-lg" disabled={submitting}>
            {submitting ? "更新中…" : "💾 更新する"}
          </button>
        </div>
      </form>
    </>
  );
}
