import { Badge, BadgeProps } from "@mui/material";
import { keyframes, styled } from "@mui/material/styles";

const pulse = keyframes`
  0%, 100% {
    transform: scale(1);
  }
  50% {
    transform: scale(1.5);
  }
`;

const StyledBadge = styled(Badge)({
  "& .MuiBadge-badge": {
    "&:not(.MuiBadge-invisible)::after": {
      content: '""',
      position: "absolute",
      inset: 0,
      borderRadius: "inherit",
      backgroundColor: "inherit",
      animation: `${pulse} 2.5s infinite ease-in-out`,
    },
  },
});

const PulsatingBadge = (props: BadgeProps) => (
  <StyledBadge {...props} variant="dot" />
);

export default PulsatingBadge;
