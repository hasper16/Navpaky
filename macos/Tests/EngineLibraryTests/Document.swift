import Foundation
import Testing

/// The JSON examples of `docs/engine-library.md`.
enum Document {
  static func start() throws -> Data {
    try #require(examples(of: "start").first)
  }

  static func object(_ json: Data) throws -> [String: Any] {
    try #require(JSONSerialization.jsonObject(with: json) as? [String: Any])
  }

  /// Returns the blocks marked with "json" and `kind`.
  static func examples(of kind: String) throws -> [Data] {
    let path = URL(filePath: #filePath)
      .appending(path: "../../../../docs/engine-library.md").standardizedFileURL
    let blocks = try String(contentsOf: path, encoding: .utf8)
      .replacing("\r\n", with: "\n")
      .split(separator: "```")
    return blocks.filter { $0.hasPrefix("json \(kind)\n") }
      .map { Data($0.drop { $0 != "\n" }.utf8) }
  }
}
