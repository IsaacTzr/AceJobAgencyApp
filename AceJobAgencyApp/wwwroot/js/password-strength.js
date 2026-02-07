// Password Strength Validator - Client-side
(function () {
    'use strict';

    // Initialize password strength checker
    window.PasswordStrengthChecker = {
        init: function (passwordFieldId, confirmPasswordFieldId, strengthIndicatorId) {
            const passwordField = document.getElementById(passwordFieldId);
            const confirmPasswordField = document.getElementById(confirmPasswordFieldId);
            const strengthIndicator = document.getElementById(strengthIndicatorId);

            if (!passwordField || !strengthIndicator) {
                console.warn('Password strength checker: Required elements not found');
                return;
            }

            // Real-time password strength checking
            passwordField.addEventListener('input', function () {
                const password = passwordField.value;
                const result = PasswordStrengthChecker.checkStrength(password);
                PasswordStrengthChecker.updateUI(strengthIndicator, result);
            });

            // Confirm password matching
            if (confirmPasswordField) {
                confirmPasswordField.addEventListener('input', function () {
                    PasswordStrengthChecker.checkPasswordMatch(
                        passwordField.value,
                        confirmPasswordField.value
                    );
                });
            }
        },

        checkStrength: function (password) {
            const result = {
                score: 0,
                strength: 'Very Weak',
                color: 'danger',
                percentage: 0,
                feedback: [],
                errors: []
            };

            if (!password || password.length === 0) {
                result.feedback.push('Enter a password to see strength');
                return result;
            }

            // Length check
            if (password.length >= 12) result.score++;
            else result.errors.push('At least 12 characters required');

            if (password.length >= 16) result.score++;
            if (password.length >= 20) result.score++;

            // Uppercase check
            if (/[A-Z]/.test(password)) {
                result.score++;
            } else {
                result.errors.push('Add uppercase letters (A-Z)');
            }

            // Lowercase check
            if (/[a-z]/.test(password)) {
                result.score++;
            } else {
                result.errors.push('Add lowercase letters (a-z)');
            }

            // Number check
            if (/[0-9]/.test(password)) {
                result.score++;
            } else {
                result.errors.push('Add numbers (0-9)');
            }

            // Special character check
            if (/[!@#$%^&*()_+\-=\[\]{};':"\\|,.<>\/?]/.test(password)) {
                result.score++;
            } else {
                result.errors.push('Add special characters (!@#$%...)');
            }

            // Character variety
            const uniqueChars = new Set(password).size;
            if (uniqueChars >= password.length * 0.6) {
                result.score++;
            }

            // Check for common patterns
            if (this.hasCommonPatterns(password)) {
                result.score -= 2;
                result.feedback.push('?? Avoid common patterns (123, abc, qwerty)');
            }

            // Calculate final strength
            if (result.score <= 2) {
                result.strength = 'Very Weak';
                result.color = 'danger';
                result.percentage = 20;
            } else if (result.score <= 4) {
                result.strength = 'Weak';
                result.color = 'warning';
                result.percentage = 40;
            } else if (result.score <= 6) {
                result.strength = 'Fair';
                result.color = 'info';
                result.percentage = 60;
            } else if (result.score <= 8) {
                result.strength = 'Strong';
                result.color = 'success';
                result.percentage = 80;
            } else {
                result.strength = 'Very Strong';
                result.color = 'success';
                result.percentage = 100;
            }

            // Add feedback
            if (result.errors.length === 0) {
                result.feedback.push('? Password meets all requirements');
            }

            if (password.length >= 16) {
                result.feedback.push('? Great length!');
            }

            return result;
        },

        hasCommonPatterns: function (password) {
            const lowerPassword = password.toLowerCase();
            const commonPatterns = [
                '123', '234', '345', '456', '567', '678', '789',
                'abc', 'bcd', 'cde', 'def', 'efg', 'fgh',
                'qwerty', 'asdf', 'zxcv', 'password', 'admin'
            ];

            for (let pattern of commonPatterns) {
                if (lowerPassword.includes(pattern)) {
                    return true;
                }
            }

            // Check for repeated characters
            if (/(.)\1{2,}/.test(password)) {
                return true;
            }

            return false;
        },

        updateUI: function (container, result) {
            let html = `
                <div class="password-strength-meter mt-2">
                    <div class="progress" style="height: 8px;">
                        <div class="progress-bar bg-${result.color}" 
                             role="progressbar" 
                             style="width: ${result.percentage}%"
                             aria-valuenow="${result.percentage}" 
                             aria-valuemin="0" 
                             aria-valuemax="100">
                        </div>
                    </div>
                    <div class="mt-1">
                        <small class="text-${result.color}">
                            <strong>Strength: ${result.strength}</strong>
                        </small>
                    </div>
            `;

            // Show errors
            if (result.errors.length > 0) {
                html += '<div class="mt-2"><small class="text-danger">';
                result.errors.forEach(error => {
                    html += `<div>? ${error}</div>`;
                });
                html += '</small></div>';
            }

            // Show feedback
            if (result.feedback.length > 0) {
                html += '<div class="mt-1"><small class="text-muted">';
                result.feedback.forEach(feedback => {
                    html += `<div>${feedback}</div>`;
                });
                html += '</small></div>';
            }

            html += '</div>';
            container.innerHTML = html;
        },

        checkPasswordMatch: function (password, confirmPassword) {
            const confirmField = document.querySelector('input[type="password"][name*="ConfirmPassword"]');
            const feedbackDiv = document.getElementById('confirm-password-feedback');

            if (!confirmPassword || confirmPassword.length === 0) {
                if (feedbackDiv) feedbackDiv.innerHTML = '';
                return;
            }

            const match = password === confirmPassword;
            const html = match
                ? '<small class="text-success">? Passwords match</small>'
                : '<small class="text-danger">? Passwords do not match</small>';

            if (feedbackDiv) {
                feedbackDiv.innerHTML = html;
            } else if (confirmField) {
                // Create feedback div if it doesn't exist
                const newFeedbackDiv = document.createElement('div');
                newFeedbackDiv.id = 'confirm-password-feedback';
                newFeedbackDiv.className = 'mt-1';
                newFeedbackDiv.innerHTML = html;
                confirmField.parentElement.appendChild(newFeedbackDiv);
            }
        }
    };

    // Auto-initialize on DOM ready
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', function () {
            // Will be initialized in specific pages
        });
    }
})();
