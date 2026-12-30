from pathlib import Path

from reportlab.lib.colors import HexColor, white
from reportlab.pdfgen import canvas
from reportlab.graphics.shapes import Drawing, Ellipse, Line, Polygon, Rect, String
from reportlab.graphics import renderPDF, renderSVG


OUT = Path(__file__).resolve().parent
NAVY = HexColor("#17324D")
BLUE = HexColor("#2673A6")
TEAL = HexColor("#148A8A")
GOLD = HexColor("#D79328")
INK = HexColor("#263746")
MUTED = HexColor("#607487")
PALE = HexColor("#F3F7FA")
LINE = HexColor("#9AABB9")
GREEN = HexColor("#25805A")
RED = HexColor("#B44545")


def rect(d, x, top, w, h, fill=white, stroke=LINE, radius=14, sw=1.5):
    y = d.height - top - h
    shape = Rect(x, y, w, h, fillColor=fill, strokeColor=stroke, strokeWidth=sw)
    d.add(shape)


def label(d, x, top, value, size=20, color=INK, bold=False, anchor="start"):
    y = d.height - top
    d.add(String(x, y, value, fontName="Helvetica-Bold" if bold else "Helvetica",
                 fontSize=size, fillColor=color, textAnchor=anchor))


def text_lines(d, x, top, lines, size=16, color=INK, leading=None, bold=False):
    step = leading or size * 1.42
    for index, line in enumerate(lines):
        label(d, x, top + index * step, line, size, color, bold)


def line(d, x1, top1, x2, top2, color=LINE, width=2, dashed=False):
    shape = Line(x1, d.height - top1, x2, d.height - top2, strokeColor=color, strokeWidth=width)
    if dashed:
        shape.strokeDashArray = [7, 5]
    d.add(shape)


def polyline(d, points, color=LINE, width=2, dashed=False):
    for a, b in zip(points, points[1:]):
        line(d, a[0], a[1], b[0], b[1], color, width, dashed)


def arrow(d, x1, top1, x2, top2, value, top, color=BLUE, dashed=False, size=16):
    line(d, x1, top1, x2, top2, color, 2, dashed)
    direction = 1 if x2 >= x1 else -1
    y = d.height - top2
    points = [x2, y, x2 - direction * 11, y + 6, x2 - direction * 11, y - 6]
    d.add(Polygon(points, fillColor=color, strokeColor=color))
    label(d, (x1 + x2) / 2, top, value, size, color, anchor="middle")


def title(d, heading, subtitle):
    label(d, 62, 62, heading, 34, NAVY, True)
    label(d, 62, 101, subtitle, 17, MUTED)
    line(d, 62, 124, d.width - 62, 124, HexColor("#DCE5EB"), 2)


def use_case_figure():
    d = Drawing(1700, 1200)
    title(d, "CampusConnect — Diagramme de cas d’utilisation",
          "Fonctions visibles selon le rôle et les règles métier principales")
    # System boundary
    rect(d, 315, 155, 1075, 955, HexColor("#FBFDFF"), HexColor("#9DB2C2"), 22, 2)
    label(d, 345, 190, "Système : CampusConnect", 22, NAVY, True)

    def usecase(cx, top, w, caption, color=BLUE, font=18):
        d.add(Ellipse(cx - w / 2, d.height - top - 37, w, 74,
                      fillColor=white, strokeColor=color, strokeWidth=2))
        label(d, cx, top + 31, caption, font, INK, anchor="middle")

    usecase(545, 275, 315, "S’inscrire / se connecter", TEAL)
    usecase(765, 430, 360, "Consulter les séances", BLUE)
    usecase(765, 590, 360, "Demander un abonnement", BLUE)
    usecase(765, 750, 360, "Réserver / annuler", BLUE)
    usecase(765, 925, 390, "Profil, paiements et notifications", BLUE, 16)
    usecase(1165, 275, 360, "Gérer membres et coachs", GOLD)
    usecase(1165, 455, 360, "Gérer forfaits et séances", GOLD)
    usecase(1165, 635, 360, "Enregistrer un paiement", GOLD)
    usecase(1165, 815, 360, "Consulter rapports et alertes", GOLD)
    usecase(1165, 980, 360, "Gérer planning et présences", TEAL)

    def actor(cx, top, name, color):
        # Stick-figure actor with a neutral role label.
        cy = d.height - top
        d.add(Ellipse(cx - 13, cy + 43, 26, 26, fillColor=white, strokeColor=color, strokeWidth=3))
        line(d, cx, top - 43, cx, top + 7, color, 3)
        line(d, cx - 25, top - 20, cx + 25, top - 20, color, 3)
        line(d, cx, top + 7, cx - 22, top + 39, color, 3)
        line(d, cx, top + 7, cx + 22, top + 39, color, 3)
        label(d, cx, top + 68, name, 18, color, True, "middle")

    actor(140, 325, "Visiteur", MUTED)
    actor(140, 740, "Membre", BLUE)
    actor(1550, 350, "Administrateur", GOLD)
    actor(1550, 895, "Coach", TEAL)

    # Actor associations
    polyline(d, [(140, 365), (270, 365), (270, 275), (388, 275)], MUTED)
    polyline(d, [(140, 780), (270, 780), (270, 430), (585, 430)], BLUE)
    polyline(d, [(140, 780), (250, 780), (250, 590), (585, 590)], BLUE)
    polyline(d, [(140, 780), (230, 780), (230, 750), (585, 750)], BLUE)
    polyline(d, [(140, 780), (215, 780), (215, 925), (570, 925)], BLUE)
    polyline(d, [(1550, 390), (1470, 390), (1470, 275), (1345, 275)], GOLD)
    polyline(d, [(1550, 390), (1490, 390), (1490, 455), (1345, 455)], GOLD)
    polyline(d, [(1550, 390), (1510, 390), (1510, 635), (1345, 635)], GOLD)
    polyline(d, [(1550, 390), (1528, 390), (1528, 815), (1345, 815)], GOLD)
    polyline(d, [(1550, 935), (1490, 935), (1490, 980), (1345, 980)], TEAL)

    # Rule note
    rect(d, 360, 1032, 1000, 54, HexColor("#FFF8E8"), HexColor("#E2C37D"), 10, 1.4)
    label(d, 380, 1065,
          "Réservation : abonnement actif, séance future non annulée et capacité disponible requis.",
          16, INK)
    label(d, 62, 1160, "Modèle établi à partir des contrôleurs, services et règles métier du projet.",
          15, MUTED)
    return d


def sequence_figure():
    d = Drawing(1700, 1350)
    title(d, "CampusConnect — Diagramme de séquence",
          "Scénario : un membre réserve une séance (MemberController -> BookingService)")
    xs = [140, 405, 680, 955, 1230, 1515]
    names = ["Membre", "MemberController", "BookingService", "ApplicationDbContext",
             "EventPublisher", "NotificationEventObserver"]
    widths = [170, 220, 210, 235, 205, 270]
    colors = [BLUE, NAVY, TEAL, MUTED, GOLD, TEAL]
    for x, name, w, color in zip(xs, names, widths, colors):
        rect(d, x - w / 2, 155, w, 62, white, color, 11, 2)
        label(d, x, 194, name, 16, color, True, "middle")
        line(d, x, 217, x, 1250, HexColor("#B8C5CF"), 1.3, True)

    arrow(d, xs[0], 260, xs[1], 260, "POST /Member/Reserve(sessionId)", 248, BLUE)
    arrow(d, xs[1], 320, xs[2], 320, "ReserveAsync(sessionId, memberId)", 308, NAVY, size=14)
    arrow(d, xs[2], 385, xs[3], 385, "Charger séance + réservations", 373, TEAL, size=14)
    arrow(d, xs[3], 440, xs[2], 440, "Séance (ou introuvable)", 428, MUTED, True, 14)
    arrow(d, xs[2], 500, xs[3], 500, "Vérifier abonnement actif", 488, TEAL, size=14)
    arrow(d, xs[3], 555, xs[2], 555, "Oui / non", 543, MUTED, True, 14)

    # Guard fragment, with error and success outcomes.
    rect(d, 545, 590, 1080, 96, HexColor("#FFF8F5"), HexColor("#DCA6A0"), 10, 1.4)
    label(d, 565, 620, "alt — garde métier", 16, RED, True)
    label(d, 565, 649,
          "[séance absente / annulée / passée, abonnement inactif, doublon ou séance complète] -> échec",
          15, INK)
    label(d, 565, 674, "[séance valide + abonnement actif + place libre] -> poursuivre", 15, INK)

    arrow(d, xs[2], 745, xs[3], 745, "Ajouter / réactiver réservation, SaveChangesAsync", 733, TEAL, size=13)
    arrow(d, xs[3], 800, xs[2], 800, "Enregistrement confirmé", 788, MUTED, True, 14)
    arrow(d, xs[2], 860, xs[4], 860, "BookingCreatedEvent(coachId, titre)", 848, TEAL, size=13)
    arrow(d, xs[4], 915, xs[5], 915, "HandleAsync(event)", 903, GOLD, size=14)
    arrow(d, xs[5], 970, xs[3], 970, "NotifyAsync / SaveChangesAsync", 958, TEAL, True, 14)
    arrow(d, xs[2], 1040, xs[1], 1040, "BookingResult (succès / échec)", 1028, NAVY, True, 14)
    arrow(d, xs[1], 1100, xs[0], 1100, "Message TempData + redirection", 1088, BLUE, True, 14)

    rect(d, 545, 1155, 1080, 74, HexColor("#EEF7F2"), HexColor("#9CCBB0"), 10, 1.3)
    label(d, 565, 1185, "Succès : la réservation est sauvegardée avant la publication de l’événement.",
          15, GREEN, True)
    label(d, 565, 1212, "L’observateur crée une notification pour le coach lié à la séance.",
          15, INK)
    label(d, 62, 1300, "Événements applicatifs traités en processus par les observateurs enregistrés.",
          15, MUTED)
    return d


def class_box(d, x, top, w, name, stereotype, fields, color=BLUE):
    h = 66 + len(fields) * 31
    rect(d, x, top, w, h, white, color, 7, 2)
    rect(d, x, top, w, 66, HexColor("#EAF2F8"), color, 7, 1.5)
    label(d, x + w / 2, top + 26, stereotype, 13, MUTED, anchor="middle")
    label(d, x + w / 2, top + 52, name, 21, color, True, "middle")
    line(d, x, top + 66, x + w, top + 66, color, 1.3)
    text_lines(d, x + 16, top + 94, fields, 15, INK, 27)
    return h


def class_figure():
    d = Drawing(1850, 1430)
    title(d, "CampusConnect — Diagramme de classes",
          "Entités métier et associations configurées dans ApplicationDbContext")
    # Associations first, so they remain behind the class boxes.
    polyline(d, [(490, 300), (550, 430), (1180, 430), (1210, 380)], BLUE, 2.2)
    label(d, 805, 455, "1 membre -> 0..* abonnements", 14, BLUE, True, "middle")

    polyline(d, [(1010, 330), (1210, 330)], GOLD, 2.2)
    label(d, 1022, 310, "1 forfait", 14, GOLD, True)
    label(d, 1190, 310, "0..*", 14, GOLD, True, "end")

    polyline(d, [(275, 370), (275, 690)], TEAL, 2.2)
    label(d, 295, 565, "1 coach", 14, TEAL, True)
    label(d, 295, 675, "0..*", 14, TEAL, True)

    polyline(d, [(490, 845), (640, 845)], BLUE, 2.2)
    label(d, 565, 675, "Séance 1 — 0..* réservations", 13, BLUE, True, "middle")

    polyline(d, [(460, 370), (555, 520), (555, 770), (640, 770)], BLUE, 2.2)
    label(d, 565, 745, "Membre 1 — 0..*", 13, BLUE, True, "middle")

    polyline(d, [(1480, 401), (1480, 690)], GOLD, 2.2)
    label(d, 1498, 555, "0..1 abonnement", 14, GOLD, True)
    label(d, 1498, 675, "0..* paiements", 14, GOLD, True)

    # Member and recording administrator are two distinct User -> Payment roles.
    polyline(d, [(475, 360), (580, 520), (1210, 520), (1280, 790)], BLUE, 2.2)
    label(d, 860, 545, "1 membre -> 0..* paiements", 14, BLUE, True, "middle")
    polyline(d, [(490, 335), (560, 590), (1210, 590), (1280, 825)], MUTED, 1.7, True)
    label(d, 860, 615, "admin enregistreur (optionnel)", 13, MUTED, anchor="middle")

    polyline(d, [(60, 340), (35, 400), (35, 1050), (145, 1090)], TEAL, 2.0)
    label(d, 52, 650, "1 utilisateur", 13, TEAL, True)
    label(d, 52, 1040, "0..*", 13, TEAL, True)

    # Main persistent entities.
    class_box(d, 60, 180, 430, "User", "IdentityUser", [
        "Id : string", "Email, FirstName, LastName", "IsActive : bool",
        "CoachSpecialties / CoachBio"
    ], NAVY)
    class_box(d, 610, 180, 400, "MembershipPlan", "Entité", [
        "Id : int", "Name : string", "MonthlyPrice : decimal",
        "DurationDays : int", "IsActive : bool"
    ], GOLD)
    class_box(d, 1210, 180, 510, "MemberSubscription", "Entité", [
        "Id : int", "StartsAtUtc / ExpiresAtUtc : DateTime",
        "Status : MembershipStatus", "MemberId / PlanId",
        "ActivateFromPayment(...)"
    ], TEAL)
    class_box(d, 60, 690, 430, "SportsSession", "Entité", [
        "Id : int", "Title : string", "StartsAtUtc : DateTime",
        "Capacity : int", "CoachId : string", "IsCancelled : bool"
    ], TEAL)
    class_box(d, 640, 690, 450, "Reservation", "Entité", [
        "Id : int", "SessionId / MemberId", "ReservedAtUtc : DateTime",
        "Status : ReservationStatus", "AttendanceMarkedAtUtc?"
    ], BLUE)
    class_box(d, 1280, 690, 500, "Payment", "Entité", [
        "Id : int", "MemberId : string", "SubscriptionId? : int",
        "Amount : decimal", "Method : PaymentMethod",
        "PaidAtUtc / Reference", "RecordedById? : string"
    ], GOLD)
    class_box(d, 60, 1090, 430, "UserNotification", "Entité", [
        "Id : int", "UserId : string", "Title / Message",
        "CreatedAtUtc / ReadAtUtc?"
    ], TEAL)
    class_box(d, 640, 1090, 450, "AuditLog", "Entité", [
        "Id : int", "EntityType / EntityId", "Action",
        "ActorUserId / ActorDisplayName", "OccurredAtUtc : DateTime"
    ], MUTED)

    rect(d, 1190, 1110, 590, 190, HexColor("#F3F7FA"), HexColor("#CAD6DE"), 12, 1.2)
    label(d, 1215, 1145, "Contraintes / précisions", 17, NAVY, True)
    text_lines(d, 1215, 1178, [
        "- Une réservation par couple séance/membre (index unique).",
        "- Les notifications appartiennent à un utilisateur.",
        "- AuditLog conserve ActorUserId sans navigation EF.",
        "- ? indique une association ou propriété facultative."
    ], 14, INK, 29)
    label(d, 62, 1390, "Cardinalités et clés étrangères selon ApplicationDbContext.OnModelCreating.",
          15, MUTED)
    return d


def main():
    diagrams = [
        ("CampusConnect_Use_Case.svg", use_case_figure()),
        ("CampusConnect_Sequence_Reservation.svg", sequence_figure()),
        ("CampusConnect_Diagramme_Classes.svg", class_figure()),
    ]
    for name, drawing in diagrams:
        renderSVG.drawToFile(drawing, str(OUT / name))

    pdf_path = OUT / "CampusConnect_Diagrammes_UML.pdf"
    page_width, page_height = 1190, 842
    pdf = canvas.Canvas(str(pdf_path), pagesize=(page_width, page_height))
    for _, drawing in diagrams:
        scale = min(page_width / drawing.width, page_height / drawing.height)
        pdf.saveState()
        pdf.translate((page_width - drawing.width * scale) / 2,
                      (page_height - drawing.height * scale) / 2)
        pdf.scale(scale, scale)
        renderPDF.draw(drawing, pdf, 0, 0)
        pdf.restoreState()
        pdf.showPage()
    pdf.save()
    print("Generated:")
    for name, _ in diagrams:
        print(OUT / name)
    print(pdf_path)


if __name__ == "__main__":
    main()
