// swift-tools-version: 6.0
import PackageDescription

let package = Package(
  name: "Navpaky",
  platforms: [.macOS(.v14)],
  targets: [
    .systemLibrary(name: "CNavpakyEngine"),
    .target(name: "EngineLibrary", dependencies: ["CNavpakyEngine"]),
    .executableTarget(name: "TypingChecks", dependencies: ["EngineLibrary"]),
    .testTarget(name: "EngineLibraryTests", dependencies: ["EngineLibrary", "TypingChecks"]),
  ]
)
