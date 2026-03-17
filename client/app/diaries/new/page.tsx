"use client";

import { useRef, useState } from "react";
import { useRouter } from "next/navigation";
import Link from "next/link";
import { createDiary, type ApiError } from "@/lib/api";

export default function NewDiaryPage() {
  const router = useRouter();
  const fileRef = useRef<HTMLInputElement>(null);

  const [preview, setPreview]   = useState<string | null>(null);
  const [fileName, setFileName] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [errors, setErrors]     = useState<Record<string, string>>({});
  const [apiError, setApiError] = useState<string | null>(null);

  function handleFileChange(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    if (!file) return;
    setFileName(file.name);
    const url = URL.createObjectURL(file);
    setPreview(url);
  }

  function validate(data: FormData): Record<string, string> {
    const errs: Record<string, string> = {};
    if (!String(data.get("title") ?? "").trim()) errs.title = "タイトルを入力してください。";
    else if (String(data.get("title")).length > 200) errs.title = "タイトルは 200 文字以内で入力してください。";
    if (!String(data.get("body") ?? "").trim()) errs.body = "本文を入力してください。";
    const image = data.get("image") as File | null;
    if (!image || image.size === 0) errs.image = "画像を選択してください。";
    else if (!image.type.startsWith("image/")) errs.image = "画像ファイルを選択してください。";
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
      const diary = await createDiary(form);
      router.push(`/diaries/${diary.id}`);
    } catch (err) {
      const apiErr = err as ApiError;
      if (apiErr.details) {
        const mapped: Record<string, string> = {};
        for (const [k, msgs] of Object.entries(apiErr.details)) {
          mapped[k] = msgs[0] ?? "";
        }
        setErrors(mapped);
      } else {
        setApiError(apiErr.message ?? "日記の保存に失敗しました。");
      }
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <>
      <div className="page-header">
        <h1 className="page-title">新しい日記を書く</h1>
        <Link href="/" className="btn btn-secondary">← 一覧へ戻る</Link>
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
            placeholder="今日の出来事"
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
            placeholder="今日はどんな一日でしたか？"
            className="form-textarea"
            rows={7}
          />
          {errors.body && <p className="form-error">{errors.body}</p>}
        </div>

        {/* 画像 */}
        <div className="form-row">
          <span className="form-label">
            画像 <span style={{ color: "var(--danger)" }}>*</span>
          </span>
          <label className="form-file-label" htmlFor="image">
            <span style={{ fontSize: "1.75rem" }}>🖼️</span>
            <span>クリックして画像を選択</span>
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
            <img src={preview} alt="プレビュー" className="form-preview" />
          )}
          {errors.image && <p className="form-error">{errors.image}</p>}
        </div>

        <div className="form-actions">
          <Link href="/" className="btn btn-secondary">キャンセル</Link>
          <button type="submit" className="btn btn-primary btn-lg" disabled={submitting}>
            {submitting ? "保存中…" : "💾 保存する"}
          </button>
        </div>
      </form>
    </>
  );
}
