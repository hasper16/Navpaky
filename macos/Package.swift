// swift-tools-version: 6.0
import PackageDescription

let package = Package(
  name: "Navpaky",
  platforms: [.macOS(.v15)],
  targets: [
    .systemLibrary(name: "CNavpakyEngine"),
    .target(name: "EngineLibrary", dependencies: ["CNavpakyEngine"]),
    .target(name: "Typing", dependencies: ["EngineLibrary"]),
    .executableTarget(name: "TypingChecks", dependencies: ["EngineLibrary", "Typing"]),
    .executableTarget(name: "NavpakyPrototype", dependencies: ["Typing"]),
    .testTarget(name: "EngineLibraryTests", dependencies: ["EngineLibrary", "TypingChecks"]),
    .testTarget(
      name: "TypingTests",
      dependencies: ["EngineLibrary", "NavpakyPrototype", "Typing", "TypingChecks"]),
  ]
)
