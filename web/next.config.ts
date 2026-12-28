import type { NextConfig } from "next";

const staticExport = process.env.MONSTERASP_STATIC_EXPORT === "true";

const nextConfig: NextConfig = staticExport
  ? { output: "export", trailingSlash: true }
  : { output: "standalone" };

export default nextConfig;
