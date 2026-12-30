import AppKit

final class AppDelegate: NSObject, NSApplicationDelegate {
    let controller = IslandController()
    private var status: NSStatusItem?
    private var updateItem: NSMenuItem?

    func applicationDidFinishLaunching(_ notification: Notification) {
        controller.setUp()

        let item = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        item.button?.image = NSImage(systemSymbolName: "capsule.fill", accessibilityDescription: "Orbit")
        item.button?.image?.isTemplate = true

        let menu = NSMenu()
        let open = NSMenuItem(title: "Open Orbit", action: #selector(openIsland), keyEquivalent: "")
        open.target = self
        menu.addItem(open)
        let settings = NSMenuItem(title: "Settings", action: #selector(openSettings), keyEquivalent: "")
        settings.target = self
        menu.addItem(settings)
        let updates = NSMenuItem(title: "Check for Updates…", action: #selector(checkUpdates), keyEquivalent: "")
        updates.target = self
        menu.addItem(updates)
        updateItem = updates
        menu.addItem(NSMenuItem.separator())
        let quit = NSMenuItem(title: "Quit Orbit", action: #selector(quit), keyEquivalent: "q")
        quit.target = self
        menu.addItem(quit)
        item.menu = menu
        status = item

        DispatchQueue.main.asyncAfter(deadline: .now() + 8) { [weak self] in
            Updater.shared.latest { value in
                guard let self, let value, Updater.newer(value, than: Updater.version) else { return }
                self.updateItem?.title = "Update Orbit to \(value)…"
            }
        }

        NotificationCenter.default.addObserver(self,
                                               selector: #selector(screensChanged),
                                               name: NSApplication.didChangeScreenParametersNotification,
                                               object: nil)
    }

    @objc private func openIsland() {
        controller.open(pin: true)
    }

    @objc private func openSettings() {
        controller.open(page: 4)
    }

    @objc private func checkUpdates() {
        controller.open(page: 4)
        controller.view.checkForUpdates()
    }

    @objc private func screensChanged() {
        controller.position()
    }

    @objc private func quit() {
        NSApp.terminate(nil)
    }

    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool {
        false
    }
}

let app = NSApplication.shared
let delegate = AppDelegate()
app.delegate = delegate
app.setActivationPolicy(.accessory)
app.run()
