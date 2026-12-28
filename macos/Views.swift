import AppKit
import MediaPlayer

extension NSColor {
    static func hex(_ value: String) -> NSColor {
        var text = value.replacingOccurrences(of: "#", with: "")
        if text.count == 3 {
            text = text.map { "\($0)\($0)" }.joined()
        }
        var number: UInt64 = 0
        Scanner(string: text).scanHexInt64(&number)
        return NSColor(srgbRed: CGFloat((number >> 16) & 0xff) / 255,
                       green: CGFloat((number >> 8) & 0xff) / 255,
                       blue: CGFloat(number & 0xff) / 255,
                       alpha: 1)
    }
}

enum Palette {
    static let ink = NSColor.hex("0B0C10")
    static let card = NSColor.hex("18181B")
    static let line = NSColor.hex("2B2B2E")
    static let white = NSColor.hex("F9F8F4")
    static let muted = NSColor.hex("A8A8AD")
    static let dim = NSColor.hex("909095")
    static let accents = ["FF814C", "76E9DE", "B2A2FF", "E5F276"].map { NSColor.hex($0) }
}

func label(_ text: String, _ size: CGFloat, _ color: NSColor, _ weight: NSFont.Weight = .regular) -> NSTextField {
    let field = NSTextField(labelWithString: text)
    field.font = NSFont.systemFont(ofSize: size, weight: weight)
    field.textColor = color
    field.isBordered = false
    field.drawsBackground = false
    field.isEditable = false
    field.isSelectable = false
    field.cell?.lineBreakMode = .byTruncatingTail
    field.alignment = .left
    return field
}

func monoLabel(_ text: String, _ size: CGFloat, _ color: NSColor, _ weight: NSFont.Weight = .regular) -> NSTextField {
    let field = label(text, size, color, weight)
    field.font = NSFont.monospacedDigitSystemFont(ofSize: size, weight: weight)
    return field
}

func styled(_ text: String, size: CGFloat, weight: NSFont.Weight, color: NSColor) -> NSAttributedString {
    NSAttributedString(string: text, attributes: [
        .foregroundColor: color,
        .font: NSFont.systemFont(ofSize: size, weight: weight)
    ])
}

func setTitle(_ button: NSButton, _ text: String, size: CGFloat, weight: NSFont.Weight, color: NSColor) {
    button.attributedTitle = styled(text, size: size, weight: weight, color: color)
}

final class ClosureButton: NSButton {
    var onClick: (() -> Void)?

    static func make(_ title: String, action: @escaping () -> Void) -> ClosureButton {
        let button = ClosureButton(title: title, target: nil, action: nil)
        button.onClick = action
        button.target = button
        button.action = #selector(ClosureButton.fire)
        button.isBordered = false
        button.setButtonType(.momentaryChange)
        button.wantsLayer = true
        button.focusRingType = .none
        button.imagePosition = .imageOnly
        return button
    }

    @objc private func fire() {
        onClick?()
    }
}

@discardableResult
func addButton(_ host: NSView, _ title: String, frame: NSRect, fg: NSColor, bg: NSColor,
               size: CGFloat = 12, weight: NSFont.Weight = .semibold, radius: CGFloat = 9,
               action: @escaping () -> Void) -> ClosureButton {
    let button = ClosureButton.make(title, action: action)
    button.frame = frame
    button.attributedTitle = styled(title, size: size, weight: weight, color: fg)
    button.layer?.backgroundColor = bg.cgColor
    button.layer?.cornerRadius = radius
    host.addSubview(button)
    return button
}

final class FlippedView: NSView {
    override var isFlipped: Bool { true }
}

final class BgView: NSView {
    private let fill: NSColor
    private let radius: CGFloat

    init(radius: CGFloat, fill: NSColor) {
        self.radius = radius
        self.fill = fill
        super.init(frame: .zero)
        wantsLayer = true
        layer?.backgroundColor = fill.cgColor
        layer?.cornerRadius = radius
    }

    required init?(coder: NSCoder) {
        fatalError("init(coder:) is not supported")
    }
}

final class EyesView: NSView {
    var gaze = CGPoint.zero {
        didSet { needsDisplay = true }
    }
    var accent = Palette.accents[0] {
        didSet { needsDisplay = true }
    }
    var closed: CGFloat = 0 {
        didSet { needsDisplay = true }
    }

    override var isFlipped: Bool { true }

    override func draw(_ dirtyRect: NSRect) {
        let box = bounds
        guard box.width > 0, box.height > 0 else { return }
        let eyeW = box.width * 0.43
        let eyeH = box.height * (1 - 0.5 * closed)
        let gap = box.width - eyeW * 2
        let top = (box.height - eyeH) / 2

        for side in 0...1 {
            let x = side == 0 ? 0 : eyeW + gap
            let shape = NSBezierPath(roundedRect: NSRect(x: x, y: top, width: eyeW, height: eyeH),
                                     xRadius: eyeW / 2, yRadius: eyeH / 2)
            Palette.white.setFill()
            shape.fill()

            let pupil = min(eyeW, eyeH) * 0.56
            let rangeX = (eyeW - pupil) / 2
            let rangeY = (eyeH - pupil) / 2
            let px = x + rangeX + gaze.x * rangeX * 0.9
            let py = top + rangeY + gaze.y * rangeY * 0.9
            Palette.ink.setFill()
            NSBezierPath(ovalIn: NSRect(x: px, y: py, width: pupil, height: pupil)).fill()

            accent.setFill()
            let sparkle = pupil * 0.28
            NSBezierPath(ovalIn: NSRect(x: px + pupil * 0.46, y: py + pupil * 0.24,
                                        width: sparkle, height: sparkle)).fill()
        }
    }

    func poke() {
        closed = 1
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.12) { [weak self] in
            self?.closed = 0
        }
    }
}

final class RingView: NSView {
    var accent = Palette.accents[0] {
        didSet { needsDisplay = true }
    }
    var seconds: Double = 0 {
        didSet { needsDisplay = true }
    }
    var fraction: Double = 1 {
        didSet { needsDisplay = true }
    }
    var showsProgress = false {
        didSet { needsDisplay = true }
    }

    override var isFlipped: Bool { true }

    override func draw(_ dirtyRect: NSRect) {
        let inset: CGFloat = 8
        let box = bounds.insetBy(dx: inset, dy: inset)
        guard box.width > 0, box.height > 0 else { return }
        let center = NSPoint(x: box.midX, y: box.midY)
        let radius = min(box.width, box.height) / 2 - 2
        let circle = NSBezierPath(ovalIn: NSRect(x: center.x - radius, y: center.y - radius,
                                                 width: radius * 2, height: radius * 2))
        NSColor.hex("242428").setStroke()
        circle.lineWidth = 3
        circle.stroke()

        let share = showsProgress ? max(0, min(1, fraction)) : max(0, min(1, seconds / 60))
        guard share > 0.001 else { return }
        let start: CGFloat = -90
        let end = start + CGFloat(360 * share)
        let arc = NSBezierPath()
        arc.appendArc(withCenter: center, radius: radius, startAngle: start, endAngle: end, clockwise: false)
        accent.setStroke()
        arc.lineWidth = 3
        arc.lineCapStyle = .round
        arc.stroke()

        let radians = Double(end) * Double.pi / 180
        let dot = NSRect(x: center.x + CGFloat(cos(radians)) * radius - 4,
                         y: center.y + CGFloat(sin(radians)) * radius - 4,
                         width: 8, height: 8)
        accent.setFill()
        NSBezierPath(ovalIn: dot).fill()
    }
}

final class BarView: NSView {
    var accent = Palette.accents[0] {
        didSet { needsDisplay = true }
    }
    var fraction: Double = 0 {
        didSet { needsDisplay = true }
    }

    override var isFlipped: Bool { true }

    override func draw(_ dirtyRect: NSRect) {
        let base = NSBezierPath(roundedRect: bounds, xRadius: bounds.height / 2, yRadius: bounds.height / 2)
        NSColor.hex("33333A").setFill()
        base.fill()
        let width = bounds.width * CGFloat(max(0, min(1, fraction)))
        guard width > 1 else { return }
        let fill = NSBezierPath(roundedRect: NSRect(x: 0, y: 0, width: width, height: bounds.height),
                                xRadius: bounds.height / 2, yRadius: bounds.height / 2)
        accent.setFill()
        fill.fill()
    }
}

struct MediaInfo {
    var title = ""
    var artist = ""
    var playing = false

    mutating func refresh() {
        guard let info = MPNowPlayingInfoCenter.default().nowPlayingInfo else {
            title = ""
            artist = ""
            playing = false
            return
        }
        title = info[MPMediaItemPropertyTitle] as? String ?? ""
        artist = info[MPMediaItemPropertyArtist] as? String ?? ""
        if let rate = info[MPNowPlayingInfoPropertyPlaybackRate] as? Double {
            playing = rate > 0
        } else if let number = info[MPNowPlayingInfoPropertyPlaybackRate] as? NSNumber {
            playing = number.doubleValue > 0
        } else {
            playing = false
        }
    }
}

enum MediaKey {
    static func playPause() {
        let flags = NSEvent.ModifierFlags(rawValue: 0xa00)
        let data1 = (16 << 16) | (0xa << 8)
        guard let event = NSEvent.otherEvent(with: .systemDefined, location: .zero,
                                            modifierFlags: flags,
                                            timestamp: ProcessInfo.processInfo.systemUptime,
                                            windowNumber: 0, context: nil, subtype: 8,
                                            data1: data1, data2: -1) else { return }
        event.cgEvent?.post(tap: .cghidEventTap)
    }
}
