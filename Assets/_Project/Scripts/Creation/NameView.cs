using RealmWardens.Core.Character;
using TMPro;
using UnityEngine;

namespace RealmWardens.Creation
{
    /// <summary>Step 4: name the character.</summary>
    public sealed class NameView : CreationView
    {
        [SerializeField] private TMP_InputField _input;
        [SerializeField] private TMP_Text _error;

        protected override void OnBind()
        {
            _input.characterLimit = CharacterNameRules.MaxLength;
            _input.onValueChanged.AddListener(text => Controller.Flow.SetName(text));
        }

        public override void Refresh()
        {
            var name = Controller.Flow.Draft.characterName;
            if (!_input.isFocused && CharacterNameRules.Normalize(_input.text) != name) _input.SetTextWithoutNotify(name);

            string message;
            switch (Controller.Flow.NameError)
            {
                case NameError.None: message = ""; break;
                case NameError.Empty: message = "Enter a name."; break;
                case NameError.TooShort: message = $"At least {CharacterNameRules.MinLength} characters."; break;
                case NameError.TooLong: message = $"At most {CharacterNameRules.MaxLength} characters."; break;
                default: message = "Letters, numbers, spaces, - _ ' only. Start with a letter or number."; break;
            }
            _error.text = message;
        }
    }
}
