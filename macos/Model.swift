import Foundation

struct Settings: Codable {
    var accent: Int = 0
    var clock24: Bool = false
    var minutes: Int = 25
    var pinned: Bool = false
    var hoverDelay: Double = 0.1

    init() {}

    enum CodingKeys: String, CodingKey {
        case accent, clock24, minutes, pinned, hoverDelay
    }

    init(from decoder: Decoder) throws {
        let values = try decoder.container(keyedBy: CodingKeys.self)
        accent = try values.decodeIfPresent(Int.self, forKey: .accent) ?? 0
        clock24 = try values.decodeIfPresent(Bool.self, forKey: .clock24) ?? false
        minutes = try values.decodeIfPresent(Int.self, forKey: .minutes) ?? 25
        pinned = try values.decodeIfPresent(Bool.self, forKey: .pinned) ?? false
        hoverDelay = try values.decodeIfPresent(Double.self, forKey: .hoverDelay) ?? 0.1
    }

    static let folder: URL = {
        let base = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask).first
            ?? URL(fileURLWithPath: NSHomeDirectory())
        return base.appendingPathComponent("Orbit", isDirectory: true)
    }()

    static func load() -> Settings {
        let file = folder.appendingPathComponent("settings.json")
        guard let data = try? Data(contentsOf: file),
              let value = try? JSONDecoder().decode(Settings.self, from: data) else { return Settings() }
        return value
    }

    func save() {
        let manager = FileManager.default
        try? manager.createDirectory(at: Settings.folder, withIntermediateDirectories: true)
        guard let data = try? JSONEncoder().encode(self) else { return }
        try? data.write(to: Settings.folder.appendingPathComponent("settings.json"))
    }
}

struct TaskItem: Codable {
    var id: String
    var title: String
    var day: Date
    var done: Bool
}

final class TaskStore {
    private(set) var items: [TaskItem] = []

    private var file: URL { Settings.folder.appendingPathComponent("tasks.json") }

    init() {
        load()
    }

    func load() {
        guard let data = try? Data(contentsOf: file),
              let list = try? JSONDecoder().decode([TaskItem].self, from: data) else { return }
        items = list
    }

    func save() {
        let manager = FileManager.default
        try? manager.createDirectory(at: Settings.folder, withIntermediateDirectories: true)
        guard let data = try? JSONEncoder().encode(items) else { return }
        try? data.write(to: file)
    }

    @discardableResult
    func add(_ title: String, day: Date = Date()) -> TaskItem? {
        let clean = title.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !clean.isEmpty else { return nil }
        let item = TaskItem(id: UUID().uuidString, title: clean, day: day, done: false)
        items.append(item)
        save()
        return item
    }

    func toggle(_ id: String) {
        guard let index = items.firstIndex(where: { $0.id == id }) else { return }
        items[index].done.toggle()
        save()
    }

    func remove(_ id: String) {
        items.removeAll { $0.id == id }
        save()
    }

    var next: TaskItem? {
        items.filter { !$0.done && Calendar.current.startOfDay(for: $0.day) <= Calendar.current.startOfDay(for: Date()) }
            .sorted { $0.day < $1.day }
            .first
    }

    var openCount: Int { items.filter { !$0.done }.count }
}

final class FocusTimer {
    enum Mode: Int, CaseIterable {
        case focus = 0
        case rest = 1
        case stopwatch = 2

        var title: String {
            switch self {
            case .focus: return "Focus"
            case .rest: return "Break"
            case .stopwatch: return "Stopwatch"
            }
        }
    }

    var mode: Mode = .focus
    var minutes: Int = 25
    private(set) var completed = 0
    private(set) var finished = false
    private var startedAt: Date?
    private var banked: TimeInterval = 0

    var running: Bool { startedAt != nil }
    var active: Bool { running || banked > 0 }

    var elapsed: TimeInterval {
        if let start = startedAt { return banked + Date().timeIntervalSince(start) }
        return banked
    }

    var progress: Double {
        if mode == .stopwatch {
            return (elapsed.truncatingRemainder(dividingBy: 60)) / 60
        }
        let total = Double(max(1, minutes)) * 60
        return min(1, elapsed / total)
    }

    var remaining: TimeInterval {
        if mode == .stopwatch { return elapsed }
        return max(0, Double(max(1, minutes)) * 60 - elapsed)
    }

    var time: String {
        let total = Int(mode == .stopwatch ? elapsed.rounded(.down) : remaining.rounded(.up))
        let hours = total / 3600
        let mins = (total % 3600) / 60
        let secs = total % 60
        if hours > 0 {
            return String(format: "%d:%02d:%02d", hours, mins, secs)
        }
        return String(format: "%02d:%02d", mins, secs)
    }

    var status: String {
        if finished { return "Session complete" }
        if running { return "In progress" }
        if active { return "Paused" }
        return "Ready to start"
    }

    func toggle() {
        if finished { reset() }
        if let start = startedAt {
            banked += Date().timeIntervalSince(start)
            startedAt = nil
        } else {
            startedAt = Date()
        }
    }

    func reset() {
        startedAt = nil
        banked = 0
        finished = false
    }

    func change(_ next: Mode, minutes value: Int) {
        reset()
        mode = next
        minutes = max(1, min(120, value))
    }

    @discardableResult
    func tick() -> Bool {
        guard mode != .stopwatch, running, progress >= 1 else { return false }
        if let start = startedAt {
            banked += Date().timeIntervalSince(start)
            startedAt = nil
        }
        finished = true
        if mode == .focus { completed += 1 }
        return true
    }
}

final class State {
    var settings: Settings
    let tasks = TaskStore()
    let timer: FocusTimer
    var media = MediaInfo()
    var pinned = false
    var page = 0

    init() {
        settings = Settings.load()
        timer = FocusTimer()
        timer.minutes = settings.minutes
        pinned = settings.pinned
    }
}

enum Calc {
    static func evaluate(_ raw: String) -> Double? {
        let cleaned = raw
            .replacingOccurrences(of: "×", with: "*")
            .replacingOccurrences(of: "÷", with: "/")
            .replacingOccurrences(of: "−", with: "-")
            .replacingOccurrences(of: " ", with: "")
        guard !cleaned.isEmpty else { return nil }
        let parser = Parser(cleaned)
        guard let value = parser.run(), value.isFinite else { return nil }
        return value
    }

    static func format(_ value: Double) -> String {
        if value == value.rounded() && abs(value) < 1e15 {
            return String(format: "%.0f", value)
        }
        var text = String(format: "%.6f", value)
        while text.hasSuffix("0") {
            text.removeLast()
        }
        if text.hasSuffix(".") {
            text.removeLast()
        }
        return text
    }
}

private final class Parser {
    private let chars: [Character]
    private var index = 0

    init(_ text: String) {
        chars = Array(text)
    }

    private func peek() -> Character? {
        index < chars.count ? chars[index] : nil
    }

    private func number() -> Double? {
        let start = index
        var seenDot = false
        while let c = peek(), c.isNumber || (c == "." && !seenDot) {
            if c == "." { seenDot = true }
            index += 1
        }
        guard start != index else { return nil }
        return Double(String(chars[start..<index]))
    }

    private func factor() -> Double? {
        if peek() == "-" {
            index += 1
            guard let value = factor() else { return nil }
            return -value
        }
        if peek() == "+" {
            index += 1
            return factor()
        }
        if peek() == "(" {
            index += 1
            guard let value = sum() else { return nil }
            if peek() == ")" { index += 1 }
            return value
        }
        guard var value = number() else { return nil }
        while peek() == "%" {
            index += 1
            value /= 100
        }
        return value
    }

    private func product() -> Double? {
        guard var value = factor() else { return nil }
        while let c = peek(), c == "*" || c == "/" {
            index += 1
            guard let rhs = factor() else { return nil }
            if c == "*" {
                value *= rhs
            } else {
                value = rhs == 0 ? 0 : value / rhs
            }
        }
        return value
    }

    private func sum() -> Double? {
        guard var value = product() else { return nil }
        while let c = peek(), c == "+" || c == "-" {
            index += 1
            guard let rhs = product() else { return nil }
            value = c == "+" ? value + rhs : value - rhs
        }
        return value
    }

    func run() -> Double? {
        guard let value = sum(), index == chars.count else { return nil }
        return value
    }
}
