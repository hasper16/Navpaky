import SwiftUI

/// The one window of the prototype.
struct ChecksView: View {
  @State var model: ChecksModel
  @State private var text = ""

  /// Permissions change outside the app, so look again once a second.
  private let clock = Timer.publish(every: 1, on: .main, in: .common).autoconnect()

  var body: some View {
    Form {
      Section("Permissions") {
        ForEach(model.steps) { step in
          LabeledContent(step.name) {
            Label(step.state, systemImage: step.isGranted ? "checkmark.circle" : "xmark.circle")
          }
        }
      }
      Section("Layouts") {
        ForEach(model.layouts, id: \.self) { layout in
          LabeledContent(layout) {
            if layout == model.activeLayout {
              Text("Active")
            } else {
              Button("Switch") { model.select(layout) }
            }
          }
        }
      }
      Section("Typing") {
        Button(model.isTyping ? "Stop" : "Start") {
          if model.isTyping { model.stopTyping() } else { model.startTyping() }
        }
        TextField("Try it here", text: $text)
      }
      Section("Results") {
        LabeledContent("Time to learn the focus", value: model.focusTimes ?? "No key yet")
        ForEach(Array(model.results.enumerated().reversed().prefix(20)), id: \.offset) { result in
          Text(result.element)
        }
      }
    }
    .formStyle(.grouped)
    .frame(minWidth: 640, minHeight: 560)
    .onReceive(clock) { _ in model.refresh() }
  }
}
