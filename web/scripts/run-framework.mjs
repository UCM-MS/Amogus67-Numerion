import { spawn } from "node:child_process";
import { fileURLToPath } from "node:url";
import { readExecutionProfile } from "./execution-profile.mjs";
import { verifyUnityRelease } from "./verify-unity-release.mjs";

const [command, ...args] = process.argv.slice(2);
if (!["dev", "build"].includes(command)) throw new Error("Expected dev or build.");
const managedLinux = readExecutionProfile() === "managed-linux";

const cli = new URL(managedLinux
  ? "../node_modules/vite/bin/vite.js"
  : "../node_modules/vinext/dist/cli.js", import.meta.url);
if (command === "build") {
  // vinext's CLI starts an async build without awaiting its module import. Await
  // the complete child process before examining its emitted client assets.
  const executable = managedLinux ? "bash" : process.execPath;
  const buildArguments = managedLinux
    ? [fileURLToPath(new URL("./build-verified.sh", import.meta.url)), ...args]
    : [fileURLToPath(cli), "build", ...args];
  const child = spawn(executable, buildArguments, { stdio: "inherit" });
  const forwardInterrupt = () => child.kill("SIGINT");
  const forwardTerminate = () => child.kill("SIGTERM");
  process.once("SIGINT", forwardInterrupt); process.once("SIGTERM", forwardTerminate);
  let status;
  try {
    status = await new Promise((resolve, reject) => {
      child.once("error", reject);
      child.once("close", (code) => resolve(code ?? 1));
    });
  } finally {
    process.removeListener("SIGINT", forwardInterrupt); process.removeListener("SIGTERM", forwardTerminate);
  }
  if (status !== 0) process.exitCode = status;
  else {
    try { console.log(JSON.stringify(await verifyUnityRelease())); }
    catch (error) { console.error("UNITY_RELEASE_GUARD_FAILED: " + error.message); process.exitCode = 1; }
  }
} else {
  // Import dev in this process so the preview owner retains its PID and signals.
  process.argv = [process.execPath, fileURLToPath(cli), command,
    ...(!managedLinux ? ["--port", "5173"] : []), ...args];
  await import(cli.href);
}
