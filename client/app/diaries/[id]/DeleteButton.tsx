"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { deleteDiary, type ApiError } from "@/lib/api";

export default function DeleteButton({ id }: { id: string }) {
  const router = useRouter();
  const [loading, setLoading] = useState(false);
  const [error, setError]     = useState<string | null>(null);

  async function handleDelete() {
    if (!confirm("この日記を削除しますか？この操作は元に戻せません。")) return;

    setLoading(true);
    setError(null);
    try {
      await deleteDiary(id);
      router.push("/");
      router.refresh();
    } catch (err) {
      setError((err as ApiError).message ?? "削除に失敗しました。");
      setLoading(false);
    }
  }

  return (
    <>
      {error && <span style={{ color: "var(--danger)", fontSize: "0.8125rem" }}>{error}</span>}
      <button
        onClick={handleDelete}
        disabled={loading}
        className="btn btn-danger"
      >
        {loading ? "削除中…" : "🗑️ 削除"}
      </button>
    </>
  );
}
