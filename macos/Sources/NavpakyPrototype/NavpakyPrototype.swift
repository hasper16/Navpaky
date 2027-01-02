import SwiftUI
import Typing

@main
enum Main {
  static func main() {
    runAsGuardIfAsked()
    NavpakyPrototype.main()
  }
}

struct NavpakyPrototype: App {
  var body: some Scene {
    Window("Navpaky prototype", id: "checks") { ChecksView(model: ChecksModel()) }
  }
}
