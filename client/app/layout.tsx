import type { Metadata } from "next";
import Link from "next/link";
import "./globals.css";

export const metadata: Metadata = {
  title: "日記帳",
  description: "画像付き日記アプリ — Next.js + .NET Core",
};

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="ja">
      <body>
        <div className="site-wrap">
          <header className="header">
            <div className="header-inner">
              <Link href="/" className="site-title">
                📔 日記帳
              </Link>
              <Link href="/diaries/new" className="btn btn-primary">
                ＋ 新しい日記
              </Link>
            </div>
          </header>

          <main className="main-content">
            <div className="container">{children}</div>
          </main>
        </div>
      </body>
    </html>
  );
}
