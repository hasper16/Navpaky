import SwiftUI

@main
struct NavpakyPrototype: App {
  var body: some Scene {
    Window("Navpaky prototype", id: "checks") { ChecksView(model: ChecksModel()) }
  }
}
