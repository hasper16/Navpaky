// swift-tools-version: 6.0
import PackageDescription

let package = Package(
  name: "Navpaky",
  platforms: [.macOS(.v14)],
  targets: [
    .systemLibrary(name: "CNavpakyEngine"),
    .target(name: "EngineLibrary", dependencies: ["CNavpakyEngine"]),
    .target(name: "Typing", dependencies: ["EngineLibrary"]),
    .executableTarget(name: "TypingChecks", dependencies: ["EngineLibrary"]),
    .testTarget(name: "EngineLibraryTests", dependencies: ["EngineLibrary", "TypingChecks"]),
    .testTarget(name: "TypingTests", dependencies: ["EngineLibrary", "Typing"]),
  ]
)
