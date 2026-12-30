import AppKit

final class Updater {
    static let version = "2.2.0"
    static let repo = "AadritIND/orbit-dynamic-island"
    static let shared = Updater()

    private var busy = false

    static func newer(_ remote: String, than local: String) -> Bool {
        let a = remote.split(separator: ".").map { Int($0) ?? 0 }
        let b = local.split(separator: ".").map { Int($0) ?? 0 }
        for i in 0..<max(a.count, b.count) {
            let x = i < a.count ? a[i] : 0
            let y = i < b.count ? b[i] : 0
            if x != y { return x > y }
        }
        return false
    }

    private func report(_ message: String, _ status: @escaping (String) -> Void) {
        DispatchQueue.main.async { status(message) }
    }

    private func request(_ url: URL) -> URLRequest {
        var request = URLRequest(url: url)
        request.setValue("Orbit-Updater", forHTTPHeaderField: "User-Agent")
        request.setValue("application/vnd.github+json", forHTTPHeaderField: "Accept")
        request.timeoutInterval = 20
        return request
    }

    func latest(_ completion: @escaping (String?) -> Void) {
        guard let url = URL(string: "https://api.github.com/repos/\(Updater.repo)/releases/latest") else {
            completion(nil)
            return
        }
        URLSession.shared.dataTask(with: request(url)) { data, _, error in
            guard error == nil, let data,
                  let object = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
                  let tag = object["tag_name"] as? String else {
                DispatchQueue.main.async { completion(nil) }
                return
            }
            let value = tag.trimmingCharacters(in: CharacterSet(charactersIn: "v"))
            DispatchQueue.main.async { completion(value) }
        }.resume()
    }

    func check(silent: Bool, status: @escaping (String) -> Void) {
        if busy {
            if !silent { report("Already checking for updates…", status) }
            return
        }
        busy = true
        if !silent { report("Checking for updates…", status) }
        latest { [weak self] value in
            guard let self else { return }
            guard let latest = value else {
                self.busy = false
                if !silent { self.report("Can't reach GitHub. Check your connection.", status) }
                return
            }
            if !Updater.newer(latest, than: Updater.version) {
                self.busy = false
                if !silent { self.report("Orbit \(Updater.version) is the latest version", status) }
                return
            }
            self.report("Downloading Orbit \(latest)…", status)
            self.download(version: latest, status: status)
        }
    }

    private func download(version: String, status: @escaping (String) -> Void) {
        guard let url = URL(string: "https://github.com/\(Updater.repo)/releases/download/v\(version)/Orbit-\(version)-macos.zip") else {
            busy = false
            report("Could not download the update. Try again.", status)
            return
        }
        URLSession.shared.downloadTask(with: request(url)) { [weak self] file, _, error in
            guard let self else { return }
            guard let file, error == nil else {
                self.busy = false
                self.report("Could not download the update. Try again.", status)
                return
            }
            let fm = FileManager.default
            let work = fm.temporaryDirectory.appendingPathComponent("orbit-update-\(UUID().uuidString)")
            do {
                try fm.createDirectory(at: work, withIntermediateDirectories: true)
                let zip = work.appendingPathComponent("Orbit.zip")
                try fm.moveItem(at: file, to: zip)
                let unpacked = work.appendingPathComponent("unpacked")
                try fm.createDirectory(at: unpacked, withIntermediateDirectories: true)
                let ditto = Process()
                ditto.executableURL = URL(fileURLWithPath: "/usr/bin/ditto")
                ditto.arguments = ["-x", "-k", zip.path, unpacked.path]
                try ditto.run()
                ditto.waitUntilExit()
                let staged = unpacked.appendingPathComponent("Orbit.app")
                guard fm.fileExists(atPath: staged.path) else {
                    self.busy = false
                    self.report("The update file was not valid", status)
                    return
                }
                self.install(staged: staged, work: work, version: version, status: status)
            } catch {
                self.busy = false
                self.report("Could not prepare the update. Try again.", status)
            }
        }.resume()
    }

    private func install(staged: URL, work: URL, version: String, status: @escaping (String) -> Void) {
        let current = Bundle.main.bundleURL
        guard current.path.hasSuffix(".app") else {
            busy = false
            report("Open the installed Orbit app to update", status)
            return
        }
        let pid = ProcessInfo.processInfo.processIdentifier
        let script = work.appendingPathComponent("apply-update.sh")
        let text = """
        #!/bin/sh
        while /bin/kill -0 \(pid) 2>/dev/null; do /bin/sleep 0.3; done
        /bin/rm -rf "\(current.path)"
        if /bin/mv "\(staged.path)" "\(current.path)"; then
          /usr/bin/xattr -dr com.apple.quarantine "\(current.path)" 2>/dev/null
          /usr/bin/open "\(current.path)"
        fi
        /bin/rm -rf "\(work.path)"
        """
        do {
            try text.write(to: script, atomically: true, encoding: .utf8)
            let process = Process()
            process.executableURL = URL(fileURLWithPath: "/bin/sh")
            process.arguments = [script.path]
            try process.run()
        } catch {
            busy = false
            report("Could not start the update. Download it from the website.", status)
            return
        }
        report("Restarting to install Orbit \(version)…", status)
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.9) {
            NSApp.terminate(nil)
        }
    }
}
