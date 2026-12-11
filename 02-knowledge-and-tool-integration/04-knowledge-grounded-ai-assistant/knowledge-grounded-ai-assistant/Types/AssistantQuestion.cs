namespace ResumeKnowledgeAssistant;

public sealed record AssistantQuestion(
    string TextString,
    EvidenceRoute EvidenceRoute,
    string? SkillString = null)
{
    public bool RequiresDocumentsBool => EvidenceRoute is EvidenceRoute.Documents or EvidenceRoute.DocumentsAndProfile;
    public bool RequiresProfileBool => EvidenceRoute is EvidenceRoute.Profile or EvidenceRoute.DocumentsAndProfile;
}
