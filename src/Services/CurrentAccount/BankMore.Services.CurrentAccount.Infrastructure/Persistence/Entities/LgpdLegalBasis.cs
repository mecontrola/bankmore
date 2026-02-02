namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;

/// <summary>
/// Represents the legal bases for data processing under LGPD (Lei Geral de Proteção de Dados).
/// These are the lawful grounds for processing personal data in Brazil.
/// </summary>
public enum LgpdLegalBasis
{
    /// <summary>
    /// Processing based on the data subject's consent.
    /// The data subject has given consent for the processing of their personal data for one or more specific purposes.
    /// </summary>
    Consent = 1,

    /// <summary>
    /// Processing necessary for compliance with a legal or regulatory obligation.
    /// The processing is necessary for compliance with a legal obligation to which the controller is subject.
    /// </summary>
    LegalObligation = 2,

    /// <summary>
    /// Processing necessary for the execution of public policies.
    /// The processing is necessary for the execution of public policies provided for in laws or regulations.
    /// </summary>
    PublicPolicy = 3,

    /// <summary>
    /// Processing necessary for research purposes.
    /// The processing is necessary for carrying out studies by research entities, ensuring anonymization when possible.
    /// </summary>
    Research = 4,

    /// <summary>
    /// Processing necessary for the execution of a contract.
    /// The processing is necessary for the execution of a contract or preliminary procedures related to a contract.
    /// </summary>
    ContractExecution = 5,

    /// <summary>
    /// Processing necessary for the exercise of rights in judicial, administrative, or arbitration proceedings.
    /// </summary>
    ExerciseOfRights = 6,

    /// <summary>
    /// Processing necessary for the protection of life or physical safety.
    /// The processing is necessary to protect the life or physical safety of the data subject or a third party.
    /// </summary>
    ProtectionOfLife = 7,

    /// <summary>
    /// Processing necessary for health protection.
    /// The processing is necessary for health protection, exclusively in procedures performed by health professionals.
    /// </summary>
    HealthProtection = 8,

    /// <summary>
    /// Processing necessary for the legitimate interests of the controller or a third party.
    /// The processing is necessary for the purposes of the legitimate interests pursued by the controller or by a third party.
    /// </summary>
    LegitimateInterest = 9,

    /// <summary>
    /// Processing necessary for credit protection.
    /// The processing is necessary for credit protection, including under the terms of the relevant legislation.
    /// </summary>
    CreditProtection = 10
}
