import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  output: "standalone",
  reactStrictMode: true,
  images: {
    remotePatterns: [
      {
        // AWS S3 直接 URL パターン: https://<bucket>.s3.<region>.amazonaws.com/...
        protocol: "https",
        hostname: "*.s3.*.amazonaws.com",
      },
      {
        // CloudFront 経由などカスタムドメインを追加する場合はここに追記
        protocol: "https",
        hostname: "*.cloudfront.net",
      },
    ],
  },
};

export default nextConfig;
